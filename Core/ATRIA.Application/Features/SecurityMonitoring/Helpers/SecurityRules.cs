using ATRIA.Application.Features.SecurityMonitoring.Results;
using ATRIA.Domain.Constants;

namespace ATRIA.Application.Features.SecurityMonitoring.Helpers;

// Güvenlik sayfasının olayları ve sayıları tek yerde. Kararlar: proje notları, "Yönetim paneli Y2 kararları (22 Aralık 2026)".
public static class SecurityRules
{
    // Üstteki 6 kart, ekrandaki sırayla
    public static readonly IReadOnlyList<SecurityEventInfo> Events =
    [
        new(SecurityEventType.FailedLogin, AuditEvents.LoginFailed.Code, "Başarısız giriş"),
        new(SecurityEventType.AccountLocked, AuditEvents.AccountLocked.Code, "Kilitlenen hesap"),
        new(SecurityEventType.RateLimited, AuditEvents.RateLimited.Code, "İstek sınırı"),
        new(SecurityEventType.BotCheckFailed, AuditEvents.BotCheckFailed.Code, "Bot doğrulaması"),
        new(SecurityEventType.InvalidSession, AuditEvents.InvalidToken.Code, "Geçersiz oturum"),
        new(SecurityEventType.Forbidden, AuditEvents.Forbidden.Code, "Yetkisiz işlem")
    ];

    public static readonly IReadOnlyList<string> EventCodes = Events.Select(e => e.Code).ToList();

    // "Dikkat" kartları. Sadece Kritik önemdekiler okunur: kilitlenen hesap müdürünse Kritik'tir, çalışanınsa değildir.
    public static readonly IReadOnlyList<string> CriticalCodes =
    [
        AuditEvents.FailedLoginBurst.Code,
        AuditEvents.MultiAccountAttempt.Code,
        AuditEvents.RefreshTokenReused.Code,
        AuditEvents.SmsPumpingSuspected.Code,
        AuditEvents.SuspiciousActivityReported.Code,
        AuditEvents.AccountLocked.Code
    ];

    public const int MaxCompanies = 6;             // "Şirketlere göre": kalanlar tek sayıda toplanır
    public const int MaxIps = 5;
    public const int MaxAttentions = 5;
    public const int MaxCriticalRows = 500;        // Saldırı uzun sürerse kayıt çok olur; en yenileri yeter

    // Aynı saldırının uyarıları arasında en fazla bu kadar boşluk olur; daha uzunsa yeni saldırı (yeni kart)
    public static readonly TimeSpan AttackGap = TimeSpan.FromMinutes(30);

    // Uyarı son 5 dakikanın denemeleriyle yazılır (LoginAttemptMonitor): saldırı uyarıdan önce başlamıştır
    public static readonly TimeSpan AlertWindow = TimeSpan.FromMinutes(5);

    // "Saldırıdan sonra giriş yapıldı mı?" bu süreye kadar bakılır
    public static readonly TimeSpan LoginAfterAttackWindow = TimeSpan.FromHours(24);

    // Uyarı e-postası: aynı saldırı için bu sürede bir, bütün saldırılar için bu sürede en fazla MaxEmailsPerWindow
    public static readonly TimeSpan EmailWindow = TimeSpan.FromHours(1);
    public const int MaxEmailsPerWindow = 5;

    public static SecurityAttentionKind KindOf(string eventCode)
    {
        if (eventCode == AuditEvents.RefreshTokenReused.Code)
        {
            return SecurityAttentionKind.SessionKeyReused;
        }

        if (eventCode == AuditEvents.SmsPumpingSuspected.Code)
        {
            return SecurityAttentionKind.SmsAbuse;
        }

        if (eventCode == AuditEvents.SuspiciousActivityReported.Code)
        {
            return SecurityAttentionKind.AccountSecured;
        }

        // Yoğun başarısız giriş ve birden çok hesap denemesi aynı saldırının iki uyarısıdır
        return eventCode == AuditEvents.AccountLocked.Code
            ? SecurityAttentionKind.ManagerLocked
            : SecurityAttentionKind.LoginAttack;
    }
}

public record SecurityEventInfo(SecurityEventType Type, string Code, string Name);