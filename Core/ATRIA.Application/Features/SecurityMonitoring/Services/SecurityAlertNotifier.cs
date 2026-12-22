using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.SecurityMonitoring.Helpers;
using ATRIA.Application.Features.SecurityMonitoring.Results;
using ATRIA.Application.Options;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Net;

namespace ATRIA.Application.Features.SecurityMonitoring.Services;

// Saldırı uyarısını uygulama sahibine e-postayla bildirir (Y2). Kritik kayıt YAZILDIKTAN sonra çağrılır.
// Çağıranlar: LoginAttemptMonitor, RefreshTokenCommandHandler, VerificationCodeService.
// Müdür kilidi ve "Bu işlemi ben yapmadım" buraya gelmez: onlarda şirkettekilere zaten e-posta gider.
// Adres Y1'deki gibi SystemHealth:AlertEmail. E-postada kişi adı ve kullanıcı adı YOKTUR.
public class SecurityAlertNotifier(
    IEmailQueue emailQueue,
    IRepository<Company> companyRepository,
    IRequestContext requestContext,

    SecurityAlertThrottle throttle,
    IOptions<SystemHealthOptions> healthOptions,
    ILogger<SecurityAlertNotifier> logger)
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    // summary: kaydın kısa açıklaması ("Son 5 dakikada 11 başarısız giriş, 3 farklı hesap")
    public async Task NotifyAsync(AuditEventDefinition alert, Guid? companyId, string? summary)
    {
        try
        {
            string? toEmail = healthOptions.Value.AlertEmail;
            if (string.IsNullOrWhiteSpace(toEmail))
            {
                logger.LogWarning("Saldırı e-postası gönderilmedi: Secrets.json'da 'SystemHealth:AlertEmail' yok.");
                return;
            }

            DateTime now = DateTime.UtcNow;
            IPAddress? ipAddress = requestContext.IpAddress;
            SecurityAttentionKind kind = SecurityRules.KindOf(alert.Code);

            if (!throttle.TryTake($"{kind}:{ipAddress}", now))
            {
                return;
            }


            var email = new SecurityAlertEmail(
                ToEmail: toEmail.Trim(),
                Title: alert.Title,
                RuleText: alert.Rule ?? alert.Title,
                SummaryText: summary,
                OccurredAtText: AppTimeZone.ToTurkeyTime(now).ToString("d MMMM yyyy, HH:mm", Turkish),
                IpAddressText: IpAddressDisplay.Format(ipAddress),
                CompanyText: await DescribeCompanyAsync(kind, companyId),
                ProtectionText: DescribeProtection(kind));

            emailQueue.Enqueue(service => service.SendSecurityAlertAsync(email, CancellationToken.None));
        }
        catch (Exception exception)
        {
            // Uyarı gönderilemedi diye kullanıcının isteği bozulmaz; kayıt zaten yazıldı
            logger.LogError(exception, "Saldırı e-postası kuyruğa bırakılamadı: {EventCode}", alert.Code);
        }
    }

    private async Task<string> DescribeCompanyAsync(SecurityAttentionKind kind, Guid? companyId)
    {
        Company? company = companyId is Guid id ? await companyRepository.GetByIdAsync(id) : null;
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