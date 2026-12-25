using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.SecurityMonitoring.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using System.Net;

namespace ATRIA.Application.Features.Auth.Services;

// Her başarısız girişten SONRA çalışır: bu IP son 5 dakikada ne yaptı?
//   - 10'dan fazla başarısız giriş → "Yoğun başarısız giriş" (Kritik)
//   - 3 ya da daha çok farklı hesap → "Birden çok hesap denendi" (Kritik)
// Her uyarı IP başına 5 dakikada en fazla bir kez yazılır. Sayım işlem kaydı tablosundan yapılır (bütün şirketler),
// ayrı bir sayaç tutulmaz. Kararlar: proje notları, "İşlem kaydı 2. adım kararları (17 Aralık 2026)".
public class LoginAttemptMonitor(
    IAuditLogStore auditLogStore,
    IAuditLog auditLog,
    IRequestContext requestContext,
    SecurityAlertNotifier alertNotifier)
{
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(5);
    private const int BurstLimit = 10;          // Bundan FAZLA başarısız giriş uyarı yazar
    private const int AccountLimit = 3;         // Bu kadar ya da daha çok farklı hesap uyarı yazar

    // companyId: uyarıyı tetikleyen denemenin şirketi (bilinmiyorsa şirketsiz yazılır, müdür görmez).
    public async Task CheckAsync(Guid? companyId, CancellationToken cancellationToken)
    {
        IPAddress? ipAddress = requestContext.IpAddress;
        if (ipAddress is null)
        {
            return;
        }

        DateTime since = DateTime.UtcNow - Window;
        AuditIpActivity activity = await auditLogStore.GetIpActivityAsync(AuditEvents.LoginFailed.Code, ipAddress, since, cancellationToken);

        if (activity.EventCount > BurstLimit)
        {
            await WriteOnceAsync(AuditEvents.FailedLoginBurst, ipAddress, activity, since, companyId, cancellationToken);
        }

        if (activity.TargetCount >= AccountLimit)
        {
            await WriteOnceAsync(AuditEvents.MultiAccountAttempt, ipAddress, activity, since, companyId, cancellationToken);
        }
    }

    private async Task WriteOnceAsync(
        AuditEventDefinition alert,
        IPAddress ipAddress,
        AuditIpActivity activity,
        DateTime since,
        Guid? companyId,
        CancellationToken cancellationToken)
    {
        bool alreadyWritten = await auditLogStore.ExistsSinceAsync(alert.Code, since, null, ipAddress, cancellationToken);
        if (alreadyWritten)
        {
            return;
        }

        string summary = $"Son 5 dakikada {activity.EventCount} başarısız giriş, {activity.TargetCount} farklı hesap";

        AuditLog record = await auditLog.AddAndSaveAsync(new AuditEntry
        {
            Event = alert,
            TargetType = AuditTargetType.IpAddress,
            TargetName = ipAddress.ToString(),
            Summary = summary,
            Details =
            [
                new AuditLogDetail { Label = "Başarısız giriş", Value = activity.EventCount.ToString() },
                new AuditLogDetail { Label = "Denenen hesap", Value = activity.TargetCount.ToString() },
                new AuditLogDetail { Label = "Süre", Value = "Son 5 dakika" }
            ],
            CompanyId = companyId,
            ActorKind = AuditActorKind.System
        }, cancellationToken);

        await alertNotifier.NotifyAsync(alert, record, summary);
        // Uygulama sahibine e-posta (Yönetim paneli Y2)
    }
}