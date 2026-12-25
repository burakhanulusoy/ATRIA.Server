using ATRIA.Application.Features.Notifications.Models;
using ATRIA.Application.Features.SecurityMonitoring.Results;
using ATRIA.Application.Helpers;
using ATRIA.Domain.Entities;
using System.Globalization;

namespace ATRIA.Application.Features.Notifications.Helpers;

// Müdüre ve İnsan Kaynakları'na giden bildirimlerin metinleri: güvenlik, abonelik, destek
public static class ManagementNotificationTexts
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    // isManager: müdürün hesabını İK açamaz, uygulama sahibi açar
    public static NotificationContent AccountSecured(AppUser user, bool isManager)
    {
        return new($"{TurkishSuffix.Genitive(user.FullName)} hesabı güvenliğe alındı", isManager
            ? "Atria yeniden açana kadar giriş yapamaz."
            : "Geçici şifre gönderene kadar giriş yapamaz.");
    }

    // record: olayın işlem kaydı, summary: "Son 5 dakikada 11 başarısız giriş, 3 farklı hesap"
    public static NotificationContent SecurityAlert(SecurityAttentionKind kind, AuditLog record, string summary)
    {
        return new(AlertTitle(kind), kind == SecurityAttentionKind.SessionKeyReused
            ? $"{TurkishSuffix.Genitive(record.TargetName)} bütün oturumları kapatıldı."
            : $"{summary}.");
    }

    public static string AlertTitle(SecurityAttentionKind kind)
    {
        return kind switch
        {
            SecurityAttentionKind.SessionKeyReused => "Şüpheli oturum",
            SecurityAttentionKind.SmsAbuse => "Şüpheli doğrulama kodu istekleri",
            _ => "Şüpheli giriş denemesi"
        };
    }

    // whenText: "7 gün sonra", "yarın", "bugün"
    public static NotificationContent SubscriptionEnding(bool isTrial, string whenText, DateOnly endDate)
    {
        return new($"{(isTrial ? "Deneme süresi" : "Abonelik")} {whenText} bitiyor", $"Son gün {endDate.ToString("d MMMM yyyy", Turkish)}");
    }

    public static NotificationContent SupportReplied(string ticketNumber, string ticketTitle)
    {
        return new("Destek talebine cevap geldi", $"{ticketNumber}, {ticketTitle}");
    }
}