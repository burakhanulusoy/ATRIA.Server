using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Logging;
using System.Globalization;

namespace ATRIA.Application.Features.MessageRetention.Jobs;

// Hangfire gece işi, her gece 03:00 (Türkiye): süresi dolan mesajları dosyalarıyla birlikte GERÇEKTEN siler (KVKK).
// Askıdaki şirketler de dahildir. Kaydı: Infrastructure/Extensions/RecurringJobRegistration.cs.
// Tekrar çalışması güvenli: silinen bir daha silinmez, yarıda kalan grup baştan denenir.
public class MessageRetentionJob(
    IRepository<Company> companyRepository,
    IRepository<MessageRetentionPolicy> policyRepository,
    IMessageRetentionStore store,
    IChatAttachmentStorage storage,
    IAuditLog auditLog,
    ILogger<MessageRetentionJob> logger)
{
    private const int BatchSize = 500;
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        DateOnly today = AppTimeZone.TodayInTurkey();
        int failedCount = 0;

        foreach (Company company in await companyRepository.GetAllAsync())
        {
            // Bir şirketteki hata diğerlerini durdurmasın
            try
            {
                await DeleteExpiredAsync(company, today, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                failedCount++;
                logger.LogError(exception, "Süresi dolan mesajlar silinemedi. Şirket: {CompanyId}", company.Id);
            }
        }

        // Hata olduysa iş başarısız sayılır, Hangfire tekrar dener
        if (failedCount > 0)
        {
            throw new InvalidOperationException($"{failedCount} şirkette süresi dolan mesajlar silinemedi. Ayrıntı logda.");
        }
    }

    private async Task DeleteExpiredAsync(Company company, DateOnly today, CancellationToken cancellationToken)
    {
        int messages = 0;
        int files = 0;

        try
        {
            // Ayar her grupta yeniden okunur: müdür tam bu sırada silmeyi durdurursa iş de durur
            while (await GetDeleteBeforeAsync(company.Id, today) is DateOnly before)
            {
                ExpiredMessageBatch batch = await store.GetBatchAsync(
                    company.Id, AppTimeZone.TurkeyDayStartUtc(before), BatchSize, cancellationToken);
                if (batch.MessageIds.Count == 0)
                {
                    break;
                }

                // Önce dosyalar: yarıda kalırsa mesajlar durur ve yeniden denenir, S3'te sahipsiz dosya kalmaz
                foreach (string key in batch.StorageKeys)
                {
                    await storage.DeleteAsync(key, cancellationToken);
                }

                await store.DeleteAsync(batch.MessageIds, cancellationToken);
                messages += batch.MessageIds.Count;
                files += batch.StorageKeys.Count;
            }
        }
        finally
        {
            // Sonraki grupta hata olsa bile silinenler kayda geçer
            if (messages > 0)
            {
                await WriteAuditAsync(company, messages, files, cancellationToken);
            }
        }
    }

    private async Task<DateOnly?> GetDeleteBeforeAsync(Guid companyId, DateOnly today)
    {
        List<MessageRetentionPolicy> policies = await policyRepository.GetWhereAsync(p => p.CompanyId == companyId);
        MessageRetentionPolicy policy = policies.FirstOrDefault() ?? new MessageRetentionPolicy { CompanyId = companyId };

        return policy.GetDeleteBefore(today);
    }

    // Sadece sayı yazılır: mesajın metni, sahibi ve sohbeti yazılmaz
    private async Task WriteAuditAsync(Company company, int messages, int files, CancellationToken cancellationToken)
    {
        logger.LogInformation("Saklama temizliği: {CompanyName}, {Messages} mesaj, {Files} dosya silindi", company.Name, messages, files);

        await auditLog.AddAndSaveAsync(new AuditEntry
        {
            Event = AuditEvents.ExpiredMessagesDeleted,
            TargetType = AuditTargetType.Company,
            TargetId = company.Id,
            TargetName = "Mesajların saklanması",
            TargetDetail = company.Name,
            Summary = $"{messages.ToString("N0", Turkish)} mesaj ve {files.ToString("N0", Turkish)} dosya",
            Details =
            [
                new AuditLogDetail { Label = "Silinen mesaj", Value = messages.ToString("N0", Turkish) },
                new AuditLogDetail { Label = "Silinen dosya", Value = files.ToString("N0", Turkish) }
            ],
            CompanyId = company.Id,
            ActorKind = AuditActorKind.System
        }, cancellationToken);
    }
}