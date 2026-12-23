using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Domain.Entities;
using System.Globalization;

namespace ATRIA.Application.Features.Auth.Services;

// Yedek kodla giriş yapıldı: hesap sahibine bilgi e-postası (zaman, IP, cihaz, kalan kod). Kayıttan SONRA çağrılır.
public class BackupCodeUsedNotifier(
    IRequestContext requestContext,
    IEmailQueue emailQueue)
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    private const string UnknownText = "Bilinmiyor";

    public void Notify(AppUser user, int remaining)
    {
        if (string.IsNullOrWhiteSpace(user.Email))
        {
            return;
        }

        var email = new BackupCodeUsedEmail(
            ToEmail: user.Email,
            ToName: user.FullName,
            RemainingText: remaining.ToString(Turkish),
            UsedAtText: AppTimeZone.ToTurkeyTime(DateTime.UtcNow).ToString("d MMMM yyyy, HH:mm", Turkish),
            IpAddressText: IpAddressDisplay.Format(requestContext.IpAddress),
            DeviceText: requestContext.Device ?? UnknownText);

        emailQueue.Enqueue(service => service.SendBackupCodeUsedAsync(email, CancellationToken.None));
    }
}