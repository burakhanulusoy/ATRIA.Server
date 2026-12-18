using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Contracts.Realtime;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Net;

namespace ATRIA.Application.Features.Auth.Services;

// "Bu işlemi ben yapmadım" ile hesap güvenliğe alındı: kime haber verilir, ne gider.
// Alıcılar: şirketin aktif İK'ları ve müdürü. Bildiren İK ise sadece müdüre, bildiren müdür ise sadece İK'lara
// (kişi kendi bildirimini almaz). Uygulama sahibine gitmez (şirket içeriği). Her alıcıya e-posta ve AccountSecured sinyali;
// bildirim merkezi yapılınca kalıcı bildirim de eklenecek.
// Bildirim kayıttan SONRA çağrılır; hata olursa güvenliğe alma geri alınmaz, hata log'a yazılır.
// Kararlar: proje notları, "Profilim P8 kararları (18 Aralık 2026)".
public class AccountSecuredNotifier(
    IUserReadService userReadService,
    UserManager<AppUser> userManager,
    IRepository<Company> companyRepository,
    IEmailQueue emailQueue,
    ISessionNotifier sessionNotifier,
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

    public async Task NotifyAsync(AppUser user, IReadOnlyList<UserContactRow> recipients, SecuredReport report)
    {
        if (recipients.Count == 0)
        {
            return;
        }

        try
        {
            Company? company = user.CompanyId is Guid companyId ? await companyRepository.GetByIdAsync(companyId) : null;

            foreach (UserContactRow recipient in recipients)
            {
                var email = new AccountSecuredEmail(
                    ToEmail: recipient.Email,
                    ToName: recipient.FullName,
                    CompanyName: company?.Name ?? "Atria",
                    PersonName: user.FullName,
                    ReportNumber: report.ReportNumber,
                    SecuredAtText: AppTimeZone.ToTurkeyTime(report.SecuredAt).ToString("d MMMM yyyy, HH:mm", Turkish),
                    SourceTitle: report.SourceTitle,
                    IpAddressText: IpAddressDisplay.Format(report.IpAddress),
                    DeviceText: report.Device ?? UnknownText);

                emailQueue.Enqueue(service => service.SendAccountSecuredAsync(email, CancellationToken.None));
            }

            await sessionNotifier.AccountSecuredAsync(recipients.Select(r => r.Id).ToList(), user.Id);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Hesap güvenliğe alındı bildirimi gönderilemedi. Kişi: {UserId}", user.Id);
        }
    }

    // Kayda yazılacak "Haber verilen" metni
    public static string DescribeRecipients(IReadOnlyList<UserContactRow> recipients)
    {
        return recipients.Count == 0 ? "Kimse (şirkette alıcı yok)" : $"{recipients.Count.ToString(Turkish)} kişiye e-posta";
    }
}

// Bildirimin verileri: kayıt numarası (K-2026-018502), an, hangi e-postadan geldiği, onaylayan isteğin IP ve cihazı
public record SecuredReport(string ReportNumber, DateTime SecuredAt, string SourceTitle, IPAddress? IpAddress, string? Device);