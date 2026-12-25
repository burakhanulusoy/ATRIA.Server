using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Contracts.Realtime;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.Notifications.Helpers;
using ATRIA.Application.Features.Notifications.Services;
using ATRIA.Application.Options;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Net;

namespace ATRIA.Application.Features.Auth.Services;

// "Bu işlemi ben yapmadım" ile hesap güvenliğe alındı: kime haber verilir, ne gider.
// Alıcılar: şirketin aktif İK'ları ve müdürü. Bildiren İK ise sadece müdüre, bildiren müdür ise sadece İK'lara
// (kişi kendi bildirimini almaz). Müdürün hesabını uygulama sahibi açtığı için o durumda ona da haber gider
// (e-posta adresi SystemHealth:AlertEmail); çalışanlarınki gitmez. Her alıcıya e-posta, bildirim ve AccountSecured sinyali.
// Bildirim kayıttan SONRA çağrılır; hata olursa güvenliğe alma geri alınmaz, hata log'a yazılır.
// Kararlar: proje notları, "Profilim P8 kararları (18 Aralık 2026)".
public class AccountSecuredNotifier(
    IUserReadService userReadService,
    UserManager<AppUser> userManager,
    IRepository<Company> companyRepository,
    IEmailQueue emailQueue,
    ISessionNotifier sessionNotifier,
    NotificationSender notifications,
    OwnerNotificationSender ownerNotifications,
    IOptions<SystemHealthOptions> healthOptions,
    ILogger<AccountSecuredNotifier> logger)
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    private const string UnknownText = "Bilinmiyor";

    // Kayda "Haber verilen" satırı yazılabilsin diye kayıttan ÖNCE okunur
    public async Task<IReadOnlyList<UserContactRow>> GetRecipientsAsync(AppUser user, CancellationToken cancellationToken)
    {
        if (user.CompanyId is not Guid companyId)
        {
            return [];
        }

        IList<string> roles = await userManager.GetRolesAsync(user);
        var recipients = new List<UserContactRow>();

        if (!roles.Contains(RoleNames.HumanResources))
        {
            recipients.AddRange(await userReadService.GetActiveUsersInRoleAsync(companyId, RoleNames.HumanResources, cancellationToken));
        }

        if (!roles.Contains(RoleNames.Manager))
        {
            recipients.AddRange(await userReadService.GetActiveUsersInRoleAsync(companyId, RoleNames.Manager, cancellationToken));
        }

        return recipients
            .Where(r => r.Id != user.Id)
            .DistinctBy(r => r.Id)
            .ToList();
    }

    public async Task NotifyAsync(AppUser user, bool isManager, IReadOnlyList<UserContactRow> recipients, SecuredReport report)
    {
        try
        {
            Company? company = user.CompanyId is Guid companyId ? await companyRepository.GetByIdAsync(companyId) : null;
            string companyName = company?.Name ?? "Atria";

            AccountSecuredAudience audience = isManager ? AccountSecuredAudience.StaffAboutManager : AccountSecuredAudience.Staff;
            foreach (UserContactRow recipient in recipients)
            {
                EnqueueEmail(recipient.Email, recipient.FullName, companyName, user, report, audience);
                await notifications.SendAsync(user.CompanyId, recipient.Id, NotificationKind.AccountSecured,
                                              ManagementNotificationTexts.AccountSecured(user, isManager), user.Id);
            }

            if (isManager)
            {
                EnqueuePlatformEmail(companyName, user, report);
                await ownerNotifications.SendAsync(NotificationKind.OwnerSecurityAlert, OwnerNotificationTexts.ManagerSecured(companyName));
            }

            if (recipients.Count > 0)
            {
                await sessionNotifier.AccountSecuredAsync(recipients.Select(r => r.Id).ToList(), user.Id);
            }
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Hesap güvenliğe alındı bildirimi gönderilemedi. Kişi: {UserId}", user.Id);
        }
    }

    private void EnqueuePlatformEmail(string companyName, AppUser user, SecuredReport report)
    {
        string? toEmail = healthOptions.Value.AlertEmail;
        if (string.IsNullOrWhiteSpace(toEmail))
        {
            logger.LogWarning("Müdür hesabı e-postası gönderilmedi: Secrets.json'da 'SystemHealth:AlertEmail' yok.");
            return;
        }

        EnqueueEmail(toEmail.Trim(), "Atria yönetimi", companyName, user, report, AccountSecuredAudience.PlatformOwner);
    }

    private void EnqueueEmail(
        string toEmail, string toName, string companyName, AppUser user, SecuredReport report, AccountSecuredAudience audience)
    {
        var email = new AccountSecuredEmail(
            ToEmail: toEmail,
            ToName: toName,
            CompanyName: companyName,
            PersonName: user.FullName,
            ReportNumber: report.ReportNumber,
            SecuredAtText: AppTimeZone.ToTurkeyTime(report.SecuredAt).ToString("d MMMM yyyy, HH:mm", Turkish),
            SourceTitle: report.SourceTitle,
            IpAddressText: IpAddressDisplay.Format(report.IpAddress),
            DeviceText: report.Device ?? UnknownText,
            Audience: audience);

        emailQueue.Enqueue(service => service.SendAccountSecuredAsync(email, CancellationToken.None));
    }

    // Kayda yazılacak "Haber verilen" metni
    public static string DescribeRecipients(IReadOnlyList<UserContactRow> recipients, bool isManager)
    {
        if (recipients.Count == 0)
        {
            return isManager ? "Atria'ya e-posta" : "Kimse (şirkette alıcı yok)";
        }

        string text = $"{recipients.Count.ToString(Turkish)} kişiye e-posta";
        return isManager ? $"{text}, ayrıca Atria'ya" : text;
    }
}

// Bildirimin verileri: kayıt numarası (K-2026-018502), an, hangi e-postadan geldiği, onaylayan isteğin IP ve cihazı
public record SecuredReport(string ReportNumber, DateTime SecuredAt, string SourceTitle, IPAddress? IpAddress, string? Device);