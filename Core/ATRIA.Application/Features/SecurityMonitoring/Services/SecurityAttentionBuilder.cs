using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.SecurityMonitoring.Helpers;
using ATRIA.Application.Features.SecurityMonitoring.Results;
using ATRIA.Application.Features.SystemHealth.Helpers;
using ATRIA.Domain.Constants;
using System.Net;
using System.Text;

namespace ATRIA.Application.Features.SecurityMonitoring.Services;

// "Dikkat" kartları: toplanmış bir olayı başlığa ve anlaşılır bir açıklamaya çevirir.
// Giriş saldırısında adresin o süredeki denemelerine ve SONRASINDA o adresten giriş yapılıp yapılmadığına bakar.
public class SecurityAttentionBuilder(ISecurityMonitoringStore store)
{
    private static readonly IReadOnlyList<string> AttackCodes = [AuditEvents.LoginFailed.Code, AuditEvents.RateLimited.Code];
    private static readonly IReadOnlyList<string> LoginCodes = [AuditEvents.LoginSucceeded.Code];

    public async Task<SecurityAttentionResult> BuildAsync(
        SecurityAttack attack, IReadOnlyDictionary<Guid, string> companyNames, CancellationToken cancellationToken)
    {
        var result = new SecurityAttentionResult
        {
            Kind = attack.Kind,
            StartedAt = attack.FirstAt,
            LastSeenAt = attack.LastAt,
            IpAddress = attack.IpAddress is null ? null : IpAddressDisplay.Format(attack.IpAddress)
        };

        string company = attack.CompanyId is Guid companyId
            ? $"{companyNames.GetValueOrDefault(companyId, SecurityEventCalculator.RemovedCompanyName)} şirketinde"
            : "Bir şirkette";

        switch (attack.Kind)
        {
            case SecurityAttentionKind.LoginAttack when attack.IpAddress is not null:
                await FillLoginAttackAsync(result, attack, attack.IpAddress, cancellationToken);
                break;

            case SecurityAttentionKind.SessionKeyReused:
                result.Title = "Eski bir oturum anahtarı tekrar kullanıldı";
                result.Detail = $"{company} bir hesapta görüldü. Anahtar çalınmış olabilir; Atria o hesabın bütün oturumlarını kapattı.";
                break;

            case SecurityAttentionKind.SmsAbuse:
                result.Title = "Şüpheli SMS kodu istekleri";
                result.Detail = $"{result.IpAddress ?? "Bir"} adresinden kısa sürede birçok farklı hesaba doğrulama kodu istendi. SMS kredisi tüketilmeye çalışılıyor olabilir.";
                break;

            case SecurityAttentionKind.AccountSecured:
                result.Title = "Bir hesap güvenliğe alındı";
                result.Detail = $"{company} bir kişi güvenlik e-postasındaki \"Bu işlemi ben yapmadım\" bağlantısını kullandı. Oturumları kapatıldı, şirketine haber verildi.";
                break;

            case SecurityAttentionKind.ManagerLocked:
                result.Title = "Müdür hesabı kilitlendi";
                result.Detail = $"{company} müdür hesabı art arda hatalı denemeler yüzünden geçici olarak kilitlendi.";
                break;

            default:
                result.Title = "Yoğun başarısız giriş";
                result.Detail = "Kısa sürede çok sayıda hatalı giriş denendi.";
                break;
        }

        return result;
    }

    private async Task FillLoginAttackAsync(
        SecurityAttentionResult result, SecurityAttack attack, IPAddress ipAddress, CancellationToken cancellationToken)
    {
        DateTime from = attack.FirstAt - SecurityRules.AlertWindow;
        DateTime to = attack.LastAt + SecurityRules.AlertWindow;

        IReadOnlyList<SecurityIpActivityRow> activity = await store.GetIpActivityAsync(AttackCodes, ipAddress, from, to, cancellationToken);
        List<SecurityIpActivityRow> failures = activity.Where(a => a.EventCode == AuditEvents.LoginFailed.Code).ToList();
        int attemptCount = failures.Sum(a => a.Count);
        int accountCount = failures.Where(a => a.TargetId is not null).Select(a => a.TargetId).Distinct().Count();
        int companyCount = failures.Where(a => a.CompanyId is not null).Select(a => a.CompanyId).Distinct().Count();

        if (failures.Count > 0)
        {
            result.StartedAt = failures.Min(a => a.FirstAt);
            result.LastSeenAt = failures.Max(a => a.LastAt);
        }

        // İlk hatalı denemeden sonraki bütün girişler: doğru şifre saldırının ortasında da bulunmuş olabilir
        IReadOnlyList<SecurityIpActivityRow> logins = await store.GetIpActivityAsync(
            LoginCodes, ipAddress, result.StartedAt, attack.LastAt + SecurityRules.LoginAfterAttackWindow, cancellationToken);
        int loginAccountCount = logins.Select(a => a.TargetId).Distinct().Count();

        result.LoggedInAfter = loginAccountCount > 0;
        result.Title = accountCount > 1 ? $"Aynı adresten {accountCount} hesap denendi" : "Aynı adresten yoğun başarısız giriş";

        var detail = new StringBuilder();
        detail.Append($"{result.IpAddress} adresinden {SystemHealthTexts.Duration(result.LastSeenAt - result.StartedAt)} içinde {attemptCount} hatalı giriş denendi");
        detail.Append(accountCount > 0 ? $" ({companyCount} şirketten {accountCount} hesap)." : " (Atria'da olmayan hesaplar).");

        if (activity.Any(a => a.EventCode == AuditEvents.RateLimited.Code))
        {
            detail.Append(" İstek sınırı adresi durdurdu.");
        }

        // Aynı ofisten çıkan herkes aynı adresi kullanır: giriş yapan saldırgan da olabilir, şirketin çalışanı da
        detail.Append(result.LoggedInAfter
            ? $" Sonrasında bu adresten {loginAccountCount} hesaba giriş yapıldı. Şirketin kendi ofisi olabilir; emin olmak için müdürüyle konuşun."
            : " Başarılı giriş olmadı.");

        result.Detail = detail.ToString();
    }
}