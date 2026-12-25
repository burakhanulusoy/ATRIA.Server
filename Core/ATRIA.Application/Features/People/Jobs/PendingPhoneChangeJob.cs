using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Extensions;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Auth.Services;
using ATRIA.Application.Features.Notifications.Helpers;
using ATRIA.Application.Features.Notifications.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.People.Jobs;

// Hangfire GECİKMELİ işi: İK müdürün numarasını değiştirdikten 24 saat sonra çalışır ve bekleyen numarayı geçerli yapar.
// İş çalıştığında durum değişmiş olabilir; o zaman numara DEĞİŞMEZ:
//   müdür iptal etti ya da numarasını kendisi değiştirdi (bekleyen numara yok),
//   İK arada başka bir numara yazdı (süre yeniden başladı; o numaranın kendi işi var),
//   hesap kapatıldı ya da güvenliğe alındı, numara bu sürede başka bir hesaba verildi.
// Kararlar: proje notları, "İki adımlı giriş kararları (23 Aralık 2026)".
public class PendingPhoneChangeJob(
    UserManager<AppUser> userManager,
    IUserReadService userReadService,
    TrustedDeviceService trustedDevices,
    NotificationSender notifications,
    IAuditLog auditLog)
{
    public async Task RunAsync(Guid userId, CancellationToken cancellationToken)
    {
        DateTime now = DateTime.UtcNow;
        AppUser? user = await userManager.FindByIdAsync(userId.ToString());
        if (user?.CompanyId is not Guid companyId
            || user.PendingPhoneNumber is not string newPhoneNumber
            || user.PendingPhoneEffectiveAt > now)
        {
            return;
        }

        string? blockedReason = null;
        if (user.Status == AccountStatus.Closed || user.SecuredAt is not null)
        {
            blockedReason = "Uygulanmadı: hesap kapalı ya da güvenliğe alınmış";
        }
        else if (await userReadService.IsPhoneNumberTakenAsync(companyId, newPhoneNumber, user.Id, cancellationToken))
        {
            blockedReason = "Uygulanmadı: numara başka bir hesapta kayıtlı";
        }

        var changes = new AuditChangeList();
        if (blockedReason is null)
        {
            changes.TrackHidden("Telefon", user.PhoneNumber, newPhoneNumber);
            user.PhoneNumber = newPhoneNumber;
            user.PhoneChangedAt = now;
            await trustedDevices.RevokeAllAsync(user.Id, now, cancellationToken);   // Her cihazda kod yeniden sorulur
        }

        user.ClearPendingPhone();

        await auditLog.AddAsync(new AuditEntry
        {
            Event = blockedReason is null ? AuditEvents.PhoneChanged : AuditEvents.PhoneChangeCancelled,
            TargetType = AuditTargetType.Person,
            TargetId = user.Id,
            TargetName = user.FullName,
            Summary = blockedReason ?? "24 saatlik bekleme süresi doldu",
            Changes = changes.Items,
            CompanyId = companyId,
            ActorKind = AuditActorKind.System
        }, cancellationToken);

        // Numara, güvenilen cihazlar ve kayıt aynı kayıtla yazılır
        (await userManager.UpdateAsync(user)).EnsureSucceeded();


        if (blockedReason is null)
        {
            await notifications.SendAsync(companyId, user.Id, NotificationKind.PhoneChanged, PersonNotificationTexts.ScheduledPhoneApplied());
        }

    }
}