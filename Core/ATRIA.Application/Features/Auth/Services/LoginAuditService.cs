using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Auth.Helpers;
using ATRIA.Application.Features.Auth.Models;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using System.Globalization;

namespace ATRIA.Application.Features.Auth.Services;

// Giriş denemelerinin işlem kaydı: başarılı giriş, başarısız giriş, hesap kilitlenmesi ve kilit e-postası.
// LoginCommandHandler sadece "ne oldu" der; kaydın nasıl yazılacağı burada.
// Kararlar: proje notları, "İşlem kaydı 2. adım kararları (17 Aralık 2026)".
public class LoginAuditService(
    IAuditLog auditLog,
    IAuditLogStore auditLogStore,
    IUnitOfWork unitOfWork,
    UserManager<AppUser> userManager,
    IRequestContext requestContext,
    IEmailQueue emailQueue,
    SuspiciousActivityLinks reportLinks,
    LoginAttemptMonitor attemptMonitor)
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    // Aynı hesaba kilit e-postası en fazla bu kadar sürede bir gider (kilit 15 dakika; saldırı sürerse saatte 4 e-posta olmasın).
    private static readonly TimeSpan LockEmailInterval = TimeSpan.FromHours(1);

    private const string UnknownText = "Bilinmiyor";

    // Başarılı giriş. Kayıt EKLENİR ama kaydedilmez: handler'ın refresh token'ı yazdığı SaveChanges'le birlikte gider.
    public async Task AddSucceededAsync(AppUser user, bool rememberMe, string verificationText, CancellationToken cancellationToken)
    {
        await auditLog.AddAsync(new AuditEntry
        {
            Event = AuditEvents.LoginSucceeded,
            TargetType = AuditTargetType.Person,
            TargetId = user.Id,
            TargetName = user.FullName,
            Details =
            [
                new AuditLogDetail { Label = "Doğrulama", Value = verificationText },
                new AuditLogDetail { Label = "Beni hatırla", Value = rememberMe ? "Evet" : "Hayır" }
            ],
            CompanyId = user.CompanyId,
            ActorUserId = user.Id
        }, cancellationToken);
    }

    // Başarısız giriş: kaydı yazar (hesap bu denemeyle kilitlendiyse kilit kaydını da), gerekiyorsa kilit e-postasını
    // kuyruğa bırakır, sonra bu IP'nin son 5 dakikasına bakar.
    public async Task RecordFailedAsync(LoginFailure failure, CancellationToken cancellationToken)
    {
        AppUser? user = failure.User;

        await auditLog.AddAsync(BuildFailedEntry(failure), cancellationToken);

        LockEmailPlan? lockEmailPlan = null;
        if (failure.LockedNow && user is not null)
        {
            lockEmailPlan = await PlanLockEmailAsync(user, failure.Company, cancellationToken);
            await auditLog.AddAsync(await BuildLockedEntryAsync(user, lockEmailPlan.Note), cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        // E-posta kayıt yazıldıktan SONRA kuyruğa girer: kayıt yazılamadıysa e-posta da gitmez.
        AccountLockedEmail? lockEmail = lockEmailPlan?.Email;
        if (lockEmail is not null)
        {
            emailQueue.Enqueue(service => service.SendAccountLockedAsync(lockEmail, CancellationToken.None));
        }

        await attemptMonitor.CheckAsync(user?.CompanyId, cancellationToken);
    }

    private AuditEntry BuildFailedEntry(LoginFailure failure)
    {
        AppUser? user = failure.User;
        var details = new List<AuditLogDetail>();

        // Kalan deneme sadece yanlış şifrede ve hesap henüz kilitlenmediyse anlamlı
        bool wrongPassword = failure.Reason == LoginFailureReasons.WrongPassword || failure.Reason == LoginFailureReasons.WrongCurrentPassword;
        if (user is not null && wrongPassword && !failure.LockedNow)
        {
            int remaining = userManager.Options.Lockout.MaxFailedAccessAttempts - user.AccessFailedCount;
            details.Add(new AuditLogDetail { Label = "Kalan deneme", Value = remaining.ToString(Turkish) });
        }

        // Hesap bilinmiyorsa kayıt şirketsiz: müdür görmez, uygulama sahibinin panelinde sayı olarak görünür.
        // Yazılan kullanıcı adı kayda geçmez (şifre yanlışlıkla kullanıcı adı alanına yazılmış olabilir).
        return new AuditEntry
        {
            Event = AuditEvents.LoginFailed,
            TargetType = AuditTargetType.Person,
            TargetId = user?.Id,
            TargetName = user?.FullName ?? AuditActorNames.Unknown,
            Summary = failure.Reason,
            Details = details,
            CompanyId = user?.CompanyId,
            // Şifre değiştirmede kişi giriş yapmış: işlemi yapan kendisi (token'dan). Girişte "Oturum açılmadı".
            ActorKind = failure.Reason == LoginFailureReasons.WrongCurrentPassword ? null : AuditActorKind.Anonymous
        };
    }

    private async Task<AuditEntry> BuildLockedEntryAsync(AppUser user, string emailNote)
    {
        LockoutOptions lockout = userManager.Options.Lockout;
        bool isManager = await userManager.IsInRoleAsync(user, RoleNames.Manager);

        return new AuditEntry
        {
            Event = AuditEvents.AccountLocked,
            TargetType = AuditTargetType.Person,
            TargetId = user.Id,
            TargetName = user.FullName,
            Summary = $"{lockout.MaxFailedAccessAttempts} hatalı denemeden sonra {lockout.DefaultLockoutTimeSpan.TotalMinutes:0} dakika kilitlendi",
            Details =
            [
                new AuditLogDetail { Label = "Kilidin açılacağı saat", Value = FormatUnlockTime(user) },
                new AuditLogDetail { Label = "E-posta bildirimi", Value = emailNote }
            ],
            Severity = isManager ? AuditSeverity.Critical : null,   // Müdür hesabı: Kritik
            CompanyId = user.CompanyId,
            ActorKind = AuditActorKind.System
        };
    }

    // Kilit e-postası gidecek mi? Gidecekse verisi, gitmeyecekse neden (kilit kaydındaki "E-posta bildirimi" satırı).
    // Bu kilidin kaydı henüz veritabanında değil, yani sorgu sadece ÖNCEKİ kilitleri görür.
    private async Task<LockEmailPlan> PlanLockEmailAsync(AppUser user, Company? company, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(user.Email))
        {
            return new LockEmailPlan(null, "Gönderilmedi, e-posta adresi yok");
        }

        if (await WasLockedRecentlyAsync(user, cancellationToken))
        {
            return new LockEmailPlan(null, "Gönderilmedi, hesap son bir saat içinde de kilitlenmişti");
        }

        // "Bu işlemi ben yapmadım" bağlantısı (P8): bilet RecordFailedAsync'in kaydıyla yazılır
        DateTime now = DateTime.UtcNow;
        IssuedLink? reportLink = reportLinks.TryIssue(user, "Hesabınız geçici olarak kilitlendi", now);

        var email = new AccountLockedEmail(
            ToEmail: user.Email,
            ToName: user.FullName,
            CompanyName: company?.Name ?? "Atria",
            AttemptCountText: userManager.Options.Lockout.MaxFailedAccessAttempts.ToString(Turkish),
            LockedAtText: AppTimeZone.ToTurkeyTime(now).ToString("d MMMM yyyy, HH:mm", Turkish),
            UnlocksAtText: FormatUnlockTime(user),
            IpAddressText: IpAddressDisplay.Format(requestContext.IpAddress),
            DeviceText: requestContext.Device ?? UnknownText,
            ReportLinkToken: reportLink?.Value);

        return new LockEmailPlan(email, "Gönderildi");
    }

    private async Task<bool> WasLockedRecentlyAsync(AppUser user, CancellationToken cancellationToken)
    {
        DateTime since = DateTime.UtcNow - LockEmailInterval;
        return await auditLogStore.ExistsSinceAsync(AuditEvents.AccountLocked.Code, since, user.Id, null, cancellationToken);
    }

    // Identity kilitlerken LockoutEnd'i yazar; e-postada ve kayıtta Türkiye saatiyle "14:32".
    private static string FormatUnlockTime(AppUser user)
    {
        if (user.LockoutEnd is null)
        {
            return UnknownText;
        }

        return AppTimeZone.ToTurkeyTime(user.LockoutEnd.Value.UtcDateTime).ToString("HH:mm", Turkish);
    }

    // Kilit e-postasının kararı: gidecekse verisi (Email), her durumda kayda yazılan açıklama (Note).
    private sealed record LockEmailPlan(AccountLockedEmail? Email, string Note);
}