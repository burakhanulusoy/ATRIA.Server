using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.SystemHealth.Helpers;

// Sistem durumunun bütün sayıları tek yerde. Kararlar: proje notları, "Atria Yönetim paneli kararları (22 Aralık 2026)".
public static class SystemHealthRules
{
    public static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan DutyInterval = TimeSpan.FromSeconds(30);     // Her API "nöbet kimde?" diye bakar, nöbetçi süresini uzatır
    public static readonly TimeSpan DutyLifetime = TimeSpan.FromSeconds(90);     // Nöbetçiden bu kadar ses çıkmazsa nöbeti başka API alır
    public static readonly TimeSpan StartupDelay = TimeSpan.FromSeconds(20);     // Hangfire ve bağlantılar açılsın
    public static readonly TimeSpan CheckTimeout = TimeSpan.FromSeconds(10);     // Bu sürede cevap yoksa Down
    public static readonly TimeSpan ManualCheckGap = TimeSpan.FromMinutes(1);    // "Şimdi kontrol et" en sık

    // Kesinti sayılması için: üst üste en az 2 başarısız kontrol ve ilk hatadan bu yana en az bu kadar süre.
    // Süre şartı, "Şimdi kontrol et"e iki kez basınca anlık bir kopmanın kesinti sayılmasını önler.
    public const int FailuresToConfirm = 2;
    public static readonly TimeSpan ConfirmAfter = TimeSpan.FromMinutes(4);

    // Bir sonuç en fazla bu kadar süreyi temsil eder. Sonraki kontrol gecikirse arası "veri yok" kalır.
    public static readonly TimeSpan SampleCoverage = TimeSpan.FromMinutes(6);

    // İki kontrol arası bundan uzunsa API kapalıydı
    public static readonly TimeSpan GapThreshold = TimeSpan.FromMinutes(15);

    public const int HistoryDays = 7;        // Bugün dahil
    public const int CellHours = 2;          // Ekrandaki her kutu
    public const int CellCount = HistoryDays * 24 / CellHours;   // 84
    public const int MaxEvents = 20;

    public static readonly TimeSpan SampleRetention = TimeSpan.FromDays(8);
    public static readonly TimeSpan IncidentRetention = TimeSpan.FromDays(365);

    // Kendi sunucumuzdakiler 1 saniyeyi, internettekiler 3 saniyeyi geçerse Yavaş
    public static TimeSpan SlowThreshold(MonitoredService service)
    {
        return service switch
        {
            MonitoredService.Api or MonitoredService.Database or MonitoredService.BackgroundJobs
                                 or MonitoredService.Realtime or MonitoredService.Redis => TimeSpan.FromSeconds(1),
            _ => TimeSpan.FromSeconds(3)
        };
    }
}