using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Notifications.Models;
using ATRIA.Application.Features.SecurityMonitoring.Results;
using ATRIA.Application.Features.SystemHealth.Helpers;
using ATRIA.Application.Helpers;
using ATRIA.Domain.Enums;
using System.Globalization;

namespace ATRIA.Application.Features.Notifications.Helpers;

// Uygulama sahibinin zilindeki metinler. Şirketin adı yazar; içeriği ve çalışanlarının adı YAZILMAZ.
public static class OwnerNotificationTexts
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    // ---------- DESTEK ----------
    // companyName boşsa talebi giriş yapamayan biri açmıştır ve şirketi belli değildir
    public static NotificationContent SupportTicketOpened(string? companyName, string ticketTitle, bool isUrgent)
    {
        return new(isUrgent ? "Yeni destek talebi, acil" : "Yeni destek talebi",
            $"{companyName ?? "Giriş yapamayan biri"}: {ticketTitle}");
    }

    // ---------- SİSTEM DURUMU ----------
    public static NotificationContent ServiceDown(MonitoredService service, DateTime startedAtUtc)
    {
        SystemHealthTexts.ServiceText text = SystemHealthTexts.For(service);
        TimeOnly startedAt = TimeOnly.FromDateTime(AppTimeZone.ToTurkeyTime(startedAtUtc));

        return new($"{text.Name} çalışmıyor", $"{text.Provider}, {TurkishSuffix.At(startedAt)} başladı");
    }

    public static NotificationContent ServiceRecovered(MonitoredService service, TimeSpan duration)
    {
        return new($"{SystemHealthTexts.For(service).Name} düzeldi", $"Kesinti {SystemHealthTexts.Duration(duration)} sürdü.");
    }

    // ---------- GÜVENLİK ----------
    public static NotificationContent SecurityAlert(SecurityAttentionKind kind, string? companyName, string summary)
    {
        string text = kind == SecurityAttentionKind.SessionKeyReused ? "Bir hesabın bütün oturumları kapatıldı" : summary;

        return new(ManagementNotificationTexts.AlertTitle(kind), companyName is null
            ? $"{text}."
            : $"{companyName}: {char.ToLower(text[0], Turkish)}{text[1..]}.");
    }

    public static NotificationContent ManagerSecured(string companyName)
    {
        return new("Müdür hesabı güvenliğe alındı", $"{companyName}. Sen yeni geçici şifre gönderene kadar giriş yapamaz.");
    }

    // ---------- YAPAY ZEKÂ ----------
    public static NotificationContent AiFallback(AiJob job, string fallbackModel)
    {
        return new("Yedek model devreye girdi", $"{AiTexts.JobName(job)} işi {fallbackModel} ile devam ediyor.");
    }

    public static NotificationContent AiFailure(AiJob job, string model, AiFailureKind kind)
    {
        return kind == AiFailureKind.NoBalance
            ? new("OpenAI hesabında bakiye yok", "Bakiye yükleyene kadar yapay zekâ çalışmaz.")
            : new("Yapay zekâ çalışmıyor", $"{AiTexts.JobName(job)}: {model} cevap vermiyor.");
    }

    public static NotificationContent AiLimitWarning(string companyName, int percent)
    {
        return new($"{companyName} yapay zekâ hakkının %{percent}'ini kullandı", "Sınıra gelince özellikler ay sonuna kadar durur.");
    }

    public static NotificationContent AiLimitReached(string companyName)
    {
        return new($"{companyName} yapay zekâ hakkını doldurdu", "Özellikler ay sonuna kadar durdu. İstersen ek hak verebilirsin.");
    }

    public static NotificationContent AiSpendingSpike(string companyName, decimal times)
    {
        return new($"{companyName} bugün normalinin {times:0} katını harcadı", "Uzun bir toplantı olabilir. Masraflardan bakabilirsin.");
    }

    public static NotificationContent AiTotalLimitReached()
    {
        return new("Yapay zekâ toplam sınırı doldu", "Şirketler durmadı. İstersen masraflardan durdurabilirsin.");
    }

    // ---------- ABONELİK ----------
    // whenText: "7 gün sonra", "yarın", "bugün"
    public static NotificationContent SubscriptionEnding(string companyName, bool isTrial, string whenText, DateOnly endDate)
    {
        return new($"{TurkishSuffix.Genitive(companyName)} {(isTrial ? "denemesi" : "aboneliği")} {whenText} bitiyor",
            $"Bitiş tarihi {endDate.ToString("d MMMM yyyy", Turkish)}");
    }
}