using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Support.Helpers;
using ATRIA.Application.Features.Support.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Logging;
using System.Globalization;

namespace ATRIA.Application.Features.Support.Jobs;

// Hangfire gece işi: her gece 01:30 (Türkiye). Kaydı: Infrastructure/Extensions/RecurringJobRegistration.cs.
//   1) Atria cevaplamış ama müşteri 7 gün yazmamış talep çözülür, açana e-posta gider.
//   2) Çözüldükten sonra 7 gün geçmiş talep kapanır.
//   3) Kapandıktan sonra 2 yıl geçmiş talep mesajları ve dosyalarıyla GERÇEKTEN silinir (KVKK).
// Tekrar çalışması güvenli: her adım sadece hâlâ koşula uyan talepleri değiştirir.
public class SupportTicketJob(
    ISupportTicketStore ticketStore,
    SupportNotificationService notificationService,
    IChatAttachmentStorage storage,
    IRepository<Company> companyRepository,
    IAuditLog auditLog,
    ILogger<SupportTicketJob> logger)
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        DateTime now = DateTime.UtcNow;

        await ResolveSilentAsync(now, cancellationToken);

        int closed = await ticketStore.CloseResolvedAsync(now - SupportRules.ReopenWindow, cancellationToken);
        if (closed > 0)
        {
            logger.LogInformation("{Count} çözülmüş destek talebi kapandı", closed);
        }

        await DeleteExpiredAsync(now, cancellationToken);
    }

    private async Task ResolveSilentAsync(DateTime now, CancellationToken cancellationToken)
    {
        DateTime silentBefore = now - SupportRules.SilenceWindow;

        foreach (Guid ticketId in await ticketStore.GetSilentTicketIdsAsync(silentBefore, cancellationToken))
        {
            // Koşul UPDATE'in içinde: müşteri tam bu anda yazdıysa talep çözülmez, e-posta da gitmez
            if (!await ticketStore.ResolveIfSilentAsync(ticketId, silentBefore, now, cancellationToken))
            {
                continue;
            }

            SupportTicket? ticket = await ticketStore.FindAsync(ticketId, SupportScope.ForOwner, cancellationToken);
            if (ticket is not null)
            {
                await notificationService.ResolvedAutomaticallyAsync(ticket, cancellationToken);
            }
        }
    }

    private async Task DeleteExpiredAsync(DateTime now, CancellationToken cancellationToken)
    {
        // Talep çözüldükten ReopenWindow kadar sonra kapanır; 2 yıl kapanıştan sayılır
        DateTime resolvedBefore = now.AddYears(-SupportRules.RetentionYears) - SupportRules.ReopenWindow;
        List<SupportExpiredRow> expired = await ticketStore.GetExpiredAsync(resolvedBefore, cancellationToken);

        var deletedByCompany = new Dictionary<Guid, int>();
        int failedCount = 0;

        foreach (SupportExpiredRow ticket in expired)
        {
            // Bir talepteki hata diğerlerini durdurmasın
            try
            {
                // Önce dosyalar: yarıda kalırsa talep durur ve ertesi gece yeniden denenir, S3'te sahipsiz dosya kalmaz
                foreach (string key in await ticketStore.GetStorageKeysAsync(ticket.Id, cancellationToken))
                {
                    await storage.DeleteAsync(key, cancellationToken);
                }

                await ticketStore.DeleteAsync(ticket.Id, cancellationToken);
                if (ticket.CompanyId is Guid companyId)
                {
                    deletedByCompany[companyId] = deletedByCompany.GetValueOrDefault(companyId) + 1;
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                failedCount++;
                logger.LogError(exception, "Süresi dolan destek talebi silinemedi: {TicketId}", ticket.Id);
            }
        }

        foreach (KeyValuePair<Guid, int> company in deletedByCompany)
        {
            await WriteCleanupAuditAsync(company.Key, company.Value, cancellationToken);
        }

        if (expired.Count > failedCount)
        {
            logger.LogInformation("Saklama temizliği: {Count} destek talebi silindi", expired.Count - failedCount);
        }

        // Hata olduysa iş başarısız sayılır, Hangfire tekrar dener (silinenler atlanır)
        if (failedCount > 0)
        {
            throw new InvalidOperationException($"{failedCount} destek talebi silinemedi. Ayrıntı logda.");
        }
    }

    // Müdür saklama süresinin işlediğini görsün; işlemi yapan "Atria (otomatik)"
    private async Task WriteCleanupAuditAsync(Guid companyId, int count, CancellationToken cancellationToken)
    {
        Company? company = await companyRepository.GetByIdAsync(companyId);

        await auditLog.AddAndSaveAsync(new AuditEntry
        {
            Event = AuditEvents.SupportTicketsCleanedUp,
            TargetType = AuditTargetType.Company,
            TargetId = companyId,
            TargetName = "Destek talepleri",
            TargetDetail = company?.Name,
            Summary = $"{count.ToString(Turkish)} talep, kapandıktan {SupportRules.RetentionYears} yıl sonra",
            Details =
            [
                new AuditLogDetail { Label = "Silinen talep", Value = count.ToString(Turkish) },
                new AuditLogDetail { Label = "Saklama süresi", Value = $"{SupportRules.RetentionYears} yıl" }
            ],
            CompanyId = companyId,
            ActorKind = AuditActorKind.System
        }, cancellationToken);
    }
}