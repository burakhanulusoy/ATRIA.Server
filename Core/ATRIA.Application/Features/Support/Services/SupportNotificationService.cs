using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Contracts.Realtime;
using ATRIA.Application.Features.Notifications.Helpers;
using ATRIA.Application.Features.Notifications.Services;
using ATRIA.Application.Features.Support.Helpers;
using ATRIA.Application.Options;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Globalization;

namespace ATRIA.Application.Features.Support.Services;

// Destek talebinde kime hangi e-posta, bildirim ve canlı sinyal gider. Hepsi talep KAYDEDİLDİKTEN sonra çağrılır;
// bildirim gönderilemezse yazılan mesaj bozulmaz, hata log'a düşer.
// E-postada ve bildirimde mesajın içeriği YOKTUR, sadece başlık. İç notta bu sınıf hiç çağrılmaz.
// Kararlar: proje notları, "Destek talepleri kararları", D2 (23 Aralık 2026).
public class SupportNotificationService(
    ISupportNotifier notifier,
    IEmailQueue emailQueue,
    IUserReadService userReadService,
    UserManager<AppUser> userManager,
    IRepository<Company> companyRepository,
    NotificationSender notifications,
    OwnerNotificationSender ownerNotifications,
    IOptions<SystemHealthOptions> healthOptions,
    ILogger<SupportNotificationService> logger)
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    // Yeni talep ya da müşterinin cevabı. turnChanged: sıra yeni mi Atria'ya geçti? Zaten cevap bekliyorsa e-posta gitmez
    // (müşteri arka arkaya 5 mesaj yazınca 5 e-posta gelmesin), sadece sinyal.
    public async Task CustomerWroteAsync(SupportTicket ticket, bool isNew, bool turnChanged, CancellationToken cancellationToken)
    {
        await RunSafelyAsync(ticket, async () =>
        {
            Company? company = ticket.CompanyId is Guid companyId ? await companyRepository.GetByIdAsync(companyId) : null;

            if (isNew)
            {
                bool isUrgent = ticket.Priority == SupportPriority.Urgent;
                await ownerNotifications.SendAsync(
                    isUrgent ? NotificationKind.OwnerUrgentSupportTicket : NotificationKind.OwnerSupportTicket,
                    OwnerNotificationTexts.SupportTicketOpened(company?.Name, ticket.Title, isUrgent), ticket.Id);
            }

            if (isNew || turnChanged)
            {
                EmailOwner(ticket, company, isNew);
            }

            await SignalAsync(ticket, cancellationToken);
        });
    }

    // Atria cevapladı (isterse aynı anda çözüldü yaptı)
    public async Task AtriaRepliedAsync(SupportTicket ticket, CancellationToken cancellationToken)
    {
        await RunSafelyAsync(ticket, async () =>
        {
            await NotifyRepliedAsync(ticket, cancellationToken);
            await EmailOpenerAsync(ticket, hasReply: true, isAutomatic: false);
            await SignalAsync(ticket, cancellationToken);
        });
    }

    // Atria cevap yazmadan "Çözüldü yap" dedi
    public async Task ResolvedByAtriaAsync(SupportTicket ticket, CancellationToken cancellationToken)
    {
        await RunSafelyAsync(ticket, async () =>
        {
            await EmailOpenerAsync(ticket, hasReply: false, isAutomatic: false);
            await SignalAsync(ticket, cancellationToken);
        });
    }

    // Gece işi: müşteri 7 gün cevap yazmadı
    public async Task ResolvedAutomaticallyAsync(SupportTicket ticket, CancellationToken cancellationToken)
    {
        await RunSafelyAsync(ticket, async () =>
        {
            await EmailOpenerAsync(ticket, hasReply: false, isAutomatic: true);
            await SignalAsync(ticket, cancellationToken);
        });
    }

    // Sadece sinyal: müşteri "Sorun çözüldü" dedi, konu ya da öncelik düzeltildi
    public async Task ChangedAsync(SupportTicket ticket, CancellationToken cancellationToken)
    {
        await RunSafelyAsync(ticket, () => SignalAsync(ticket, cancellationToken));
    }

    private async Task SignalAsync(SupportTicket ticket, CancellationToken cancellationToken)
    {
        await notifier.OwnerTicketChangedAsync(ticket.Id);

        List<Guid> userIds = await GetCompanyAudienceAsync(ticket, cancellationToken);
        if (userIds.Count > 0)
        {
            await notifier.CompanyTicketChangedAsync(userIds, ticket.Id);
        }
    }

    private async Task NotifyRepliedAsync(SupportTicket ticket, CancellationToken cancellationToken)
    {
        string number = SupportTexts.Number(ticket.Number, ticket.CreatedAt);

        foreach (Guid userId in await GetCompanyAudienceAsync(ticket, cancellationToken))
        {
            await notifications.SendAsync(ticket.CompanyId, userId, NotificationKind.SupportReplied,
                ManagementNotificationTexts.SupportReplied(number, ticket.Title), ticket.Id);
        }
    }

    // Talebi açan ve şirketin müdürü. Giriş yapamayanın talebi şirkete duyurulmaz (müdür onu göremez): boş liste.
    private async Task<List<Guid>> GetCompanyAudienceAsync(SupportTicket ticket, CancellationToken cancellationToken)
    {
        if (ticket.OpenedById is not Guid openerId || ticket.CompanyId is not Guid companyId)
        {
            return [];
        }

        IReadOnlyList<UserContactRow> managers = await userReadService.GetActiveUsersInRoleAsync(companyId, RoleNames.Manager, cancellationToken);
        return managers.Select(m => m.Id).Append(openerId).Distinct().ToList();
    }

    private void EmailOwner(SupportTicket ticket, Company? company, bool isNew)
    {
        string? toEmail = healthOptions.Value.AlertEmail;
        if (string.IsNullOrWhiteSpace(toEmail))
        {
            logger.LogWarning("Destek e-postası gönderilmedi: Secrets.json'da 'SystemHealth:AlertEmail' yok.");
            return;
        }

        string openerDetail = ticket.OpenedById is null ? "Kimliği doğrulanmadı" : DisplayNames.ForRole(ticket.OpenedByRole);

        var email = new SupportWaitingEmail(
            ToEmail: toEmail.Trim(),
            IsNew: isNew,
            IsUrgent: ticket.Priority == SupportPriority.Urgent,
            Number: SupportTexts.Number(ticket.Number, ticket.CreatedAt),
            Title: ticket.Title,
            TopicText: SupportTexts.ForTopic(ticket.Topic),
            CompanyText: company?.Name ?? "Belli değil",
            OpenerText: $"{ticket.OpenedByName} · {openerDetail}",
            WrittenAtText: Format(ticket.LastActivityAt),
            TicketId: ticket.Id.ToString());

        emailQueue.Enqueue(service => service.SendSupportWaitingAsync(email, CancellationToken.None));
    }

    private async Task EmailOpenerAsync(SupportTicket ticket, bool hasReply, bool isAutomatic)
    {
        // Giriş yapamayana cevap başka yoldan gider (SupportAnswerEmailJob); hesabı kapanmış kişiye gitmez
        AppUser? opener = ticket.OpenedById is Guid openerId ? await userManager.FindByIdAsync(openerId.ToString()) : null;
        if (opener?.Email is null || opener.Status == AccountStatus.Closed)
        {
            return;
        }

        bool isResolved = ticket.Status == SupportTicketStatus.Resolved;
        var email = new SupportUpdatedEmail(
            ToEmail: opener.Email,
            ToName: opener.FullName,
            HasReply: hasReply,
            IsResolved: isResolved,
            IsAutomatic: isAutomatic,
            Number: SupportTexts.Number(ticket.Number, ticket.CreatedAt),
            Title: ticket.Title,
            UpdatedAtText: Format(ticket.LastActivityAt),
            ReopensUntilText: isResolved && ticket.ResolvedAt is DateTime resolvedAt ? Format(resolvedAt + SupportRules.ReopenWindow) : null,
            TicketId: ticket.Id.ToString());

        emailQueue.Enqueue(service => service.SendSupportUpdatedAsync(email, CancellationToken.None));
    }

    private async Task RunSafelyAsync(SupportTicket ticket, Func<Task> notify)
    {
        try
        {
            await notify();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Destek bildirimi gönderilemedi. Talep: {TicketId}", ticket.Id);
        }
    }

    private static string Format(DateTime utcTime)
    {
        return AppTimeZone.ToTurkeyTime(utcTime).ToString("d MMMM yyyy, HH:mm", Turkish);
    }
}