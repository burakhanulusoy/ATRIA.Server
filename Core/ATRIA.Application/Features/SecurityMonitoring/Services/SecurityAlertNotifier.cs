using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.Notifications.Helpers;
using ATRIA.Application.Features.Notifications.Services;
using ATRIA.Application.Features.SecurityMonitoring.Helpers;
using ATRIA.Application.Features.SecurityMonitoring.Results;
using ATRIA.Application.Options;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Net;

namespace ATRIA.Application.Features.SecurityMonitoring.Services;

// Saldırı uyarısı: şirketin müdürüne bildirim, uygulama sahibine bildirim ve e-posta (Y2). Kritik kayıt YAZILDIKTAN sonra çağrılır.
// Çağıranlar: LoginAttemptMonitor, RefreshTokenCommandHandler, VerificationCodeService.
// Müdür kilidi ve "Bu işlemi ben yapmadım" buraya gelmez: onlarda şirkettekilere zaten e-posta gider.
// Adres Y1'deki gibi SystemHealth:AlertEmail. Uygulama sahibine gidende kişi adı ve kullanıcı adı YOKTUR.
public class SecurityAlertNotifier(
    IEmailQueue emailQueue,
    IRepository<Company> companyRepository,
    IUserReadService userReadService,
    NotificationSender notifications,
    OwnerNotificationSender ownerNotifications,
    IRequestContext requestContext,
    SecurityAlertThrottle throttle,
    IOptions<SystemHealthOptions> healthOptions,
    ILogger<SecurityAlertNotifier> logger)
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    // record: yazılan kayıt, summary: kısa açıklaması ("Son 5 dakikada 11 başarısız giriş, 3 farklı hesap")
    public async Task NotifyAsync(AuditEventDefinition alert, AuditLog record, string summary)
    {
        try
        {
            DateTime now = DateTime.UtcNow;
            IPAddress? ipAddress = requestContext.IpAddress;
            SecurityAttentionKind kind = SecurityRules.KindOf(alert.Code);
            Company? company = record.CompanyId is Guid id ? await companyRepository.GetByIdAsync(id) : null;

            if (company is not null && await throttle.TryTakeForCompanyAsync(company.Id, kind))
            {
                await NotifyManagersAsync(company.Id, kind, record, summary);
            }

            if (await throttle.TryTakeForOwnerAsync(kind, ipAddress))
            {
                await ownerNotifications.SendAsync(NotificationKind.OwnerSecurityAlert, OwnerNotificationTexts.SecurityAlert(kind, company?.Name, summary));
                EnqueueEmail(alert, kind, company, summary, ipAddress, now);
            }
        }
        catch (Exception exception)
        {
            // Uyarı gönderilemedi diye kullanıcının isteği bozulmaz; kayıt zaten yazıldı
            logger.LogError(exception, "Saldırı uyarısı gönderilemedi: {EventCode}", alert.Code);
        }
    }

    private async Task NotifyManagersAsync(Guid companyId, SecurityAttentionKind kind, AuditLog record, string summary)
    {
        foreach (UserContactRow manager in await userReadService.GetActiveUsersInRoleAsync(companyId, RoleNames.Manager))
        {
            await notifications.SendAsync(companyId, manager.Id, NotificationKind.SecurityAlert,
                ManagementNotificationTexts.SecurityAlert(kind, record, summary), record.Id);
        }
    }

    private void EnqueueEmail(
        AuditEventDefinition alert, SecurityAttentionKind kind, Company? company, string summary, IPAddress? ipAddress, DateTime now)
    {
        string? toEmail = healthOptions.Value.AlertEmail;
        if (string.IsNullOrWhiteSpace(toEmail))
        {
            logger.LogWarning("Saldırı e-postası gönderilmedi: Secrets.json'da 'SystemHealth:AlertEmail' yok.");
            return;
        }

        var email = new SecurityAlertEmail(
            ToEmail: toEmail.Trim(),
            Title: alert.Title,
            RuleText: alert.Rule ?? alert.Title,
            SummaryText: summary,
            OccurredAtText: AppTimeZone.ToTurkeyTime(now).ToString("d MMMM yyyy, HH:mm", Turkish),
            IpAddressText: IpAddressDisplay.Format(ipAddress),
            CompanyText: DescribeCompany(kind, company),
            ProtectionText: DescribeProtection(kind));

        emailQueue.Enqueue(service => service.SendSecurityAlertAsync(email, CancellationToken.None));
    }

    private static string DescribeCompany(SecurityAttentionKind kind, Company? company)
    {
        if (company is null)
        {
            return "Belli değil";
        }

        // Giriş ve SMS saldırısında birden çok şirket denenmiş olabilir
        return kind == SecurityAttentionKind.SessionKeyReused ? company.Name : $"{company.Name} (son denenen)";
    }

    private static string DescribeProtection(SecurityAttentionKind kind)
    {
        return kind switch
        {
            SecurityAttentionKind.SessionKeyReused => "O hesabın bütün oturumları kapatıldı, kişi yeniden giriş yapacak.",
            SecurityAttentionKind.SmsAbuse => "Aynı adresten gelen kod istekleri ve hesap başına gönderilen SMS sayısı sınırlı.",
            _ => "Çok hatalı denenen hesap geçici olarak kilitlenir, aynı adresten gelen yoğun istekler durdurulur."
        };
    }
}