using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.SystemHealth.Helpers;

// Sistem durumu ekranının ve uyarı e-postalarının Türkçe metinleri
public static class SystemHealthTexts
{
    // Name: ekrandaki ad, Provider: altındaki küçük yazı, Impact: bozulunca ne çalışmaz
    public record ServiceText(string Name, string Provider, string Impact);

    public record JobText(string Name, string Description);

    // Tekrarlayan işler, ekrandaki sırayla. Anahtarlar RecurringJobRegistration'daki iş adları.
    private static readonly IReadOnlyList<KeyValuePair<string, JobText>> Jobs =
    [
        new("meeting-reconcile", new JobText("Toplantı eşitleme", "Kopan toplantıları kapatır")),
        new("morning-summary", new JobText("Sabah özeti", "Mesai başında çalışanlara gönderir")),
        new("leave-presence-midnight", new JobText("İzin durumları", "İzne çıkan ve dönenleri günceller")),
        new("activity-summary-nightly", new JobText("Aktiflik özeti", "Raporların günlük özetini çıkarır")),
        new("company-subscription-nightly", new JobText("Abonelik kontrolü", "Süresi biten şirketleri bulur")),
        new("support-tickets-nightly", new JobText("Destek talepleri", "Yazılmayanları çözer, eskileri siler")),
        new("assistant-messages-nightly", new JobText("Asistan mesajları", "90 günü geçenleri siler")),
        new("notifications-nightly", new JobText("Bildirimler", "90 günü geçenleri siler")),
        new("meeting-speech-hourly", new JobText("Toplantı konuşmaları", "Özeti çıkmayanları 24 saatte siler")),
        new("meeting-notes-nightly", new JobText("Not alma onayları", "2 yılı geçenleri siler")),
        new("message-retention-nightly", new JobText("Süresi dolan mesajlar", "Şirketin saklama süresine göre siler")),
        new("public-holidays-yearly", new JobText("Resmî tatiller", "Gelecek yılın tatillerini ekler"))
    ];

    public static ServiceText For(MonitoredService service)
    {
        return service switch
        {
            MonitoredService.Api => new("API", "Bütün istekler", "Uygulama yavaş ya da kapalı olabilir."),
            MonitoredService.Database => new("Veritabanı", "PostgreSQL", "Kimse giriş yapamaz, Atria kullanılamaz."),
            MonitoredService.BackgroundJobs => new("Arka plan işleri", "Hangfire", "E-postalar ve gece işleri bekler, düzelince gönderilir."),
            MonitoredService.LiveKit => new("Görüntülü toplantı", "LiveKit", "Toplantılar ve görüntülü aramalar açılamaz."),
            MonitoredService.Documents => new("Belgeler", "Amazon S3", "Özlük belgeleri ve sohbet dosyaları açılamaz."),
            MonitoredService.Photos => new("Fotoğraflar", "Azure Blob", "Profil fotoğrafları ve şirket logoları görünmez."),
            MonitoredService.Email => new("E-posta", "SMTP", "E-postalar bekler, düzelince gönderilir. Uyarı e-postası da gelemez."),
            MonitoredService.Sms => new("SMS", "TurkeySMS", "Doğrulama kodları gönderilemez."),
            MonitoredService.Realtime => new("Canlı bildirimler", "SignalR", "Durumlar ve mesajlar sayfa yenilenmeden güncellenmez."),
            MonitoredService.Redis => new("Ortak bellek", "Redis", "Durumlar ve mesajlar sayfa yenilenmeden güncellenmez."),
            MonitoredService.OpenAi => new("Yapay zekâ", "OpenAI", "Not alma, özet ve asistan soruları çalışmaz."),
            _ => new(service.ToString(), string.Empty, string.Empty)
        };
    }

    // "Görüntülü toplantı (LiveKit)"
    public static string FullName(MonitoredService service)
    {
        ServiceText text = For(service);
        return service == MonitoredService.Api ? text.Name : $"{text.Name} ({text.Provider})";
    }

    public static string ForStatus(ServiceHealthStatus? status)
    {
        return status switch
        {
            ServiceHealthStatus.Healthy => "Çalışıyor",
            ServiceHealthStatus.Slow => "Yavaş",
            ServiceHealthStatus.Down => "Cevap vermiyor",
            ServiceHealthStatus.Disabled => "Geliştirme modu",
            _ => "Henüz bakılmadı"
        };
    }

    public static string ForOutcome(BackgroundJobOutcome outcome)
    {
        return outcome switch
        {
            BackgroundJobOutcome.Succeeded => "Başarılı",
            BackgroundJobOutcome.Running => "Çalışıyor",
            BackgroundJobOutcome.Retrying => "Tekrar denenecek",
            BackgroundJobOutcome.Failed => "Başarısız",
            _ => "Henüz çalışmadı"
        };
    }

    // Tanınmayan iş (yeni eklenip buraya yazılmamış) kendi adıyla görünür
    public static JobText ForJob(string jobId)
    {
        int index = JobOrder(jobId);
        return index < Jobs.Count ? Jobs[index].Value : new JobText(jobId, string.Empty);
    }

    public static int JobOrder(string jobId)
    {
        for (int i = 0; i < Jobs.Count; i++)
        {
            if (Jobs[i].Key == jobId)
            {
                return i;
            }
        }

        return Jobs.Count;
    }

    // "25 dakika", "2 saat 5 dakika", "3 gün 4 saat"
    public static string Duration(TimeSpan duration)
    {
        (string first, string? second) = Split(duration);
        return second is null ? first : $"{first} {second}";
    }

    // "25 dakikadır", "2 saattir", "3 gündür": en büyük birim yeter
    public static string Since(TimeSpan duration)
    {
        if (duration.TotalDays >= 1)
        {
            return $"{(int)duration.TotalDays} gündür";
        }

        return duration.TotalHours >= 1
            ? $"{(int)duration.TotalHours} saattir"
            : $"{Math.Max((int)Math.Round(duration.TotalMinutes), 1)} dakikadır";
    }

    private static (string First, string? Second) Split(TimeSpan duration)
    {
        // Yuvarlama önce: 59,6 dakika "1 saat" olsun, "60 dakika" değil
        long minutes = Math.Max((long)Math.Round(duration.TotalMinutes), 1);
        long days = minutes / 1440;
        long hours = minutes % 1440 / 60;
        long rest = minutes % 60;

        if (days > 0)
        {
            return ($"{days} gün", hours > 0 ? $"{hours} saat" : null);
        }

        return hours > 0
            ? ($"{hours} saat", rest > 0 ? $"{rest} dakika" : null)
            : ($"{rest} dakika", null);
    }
}