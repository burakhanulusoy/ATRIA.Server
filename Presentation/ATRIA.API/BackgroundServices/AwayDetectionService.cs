using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Office.Services;
using ATRIA.Application.Features.Reports.Services;
using ATRIA.Application.Options;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Options;

namespace ATRIA.API.BackgroundServices;

// API çalıştığı sürece arka planda dönen görev. Her 30 saniyede:
//   1) Bu API'ye bağlı kişileri ortak defterde tazeler (Redis; "hâlâ buradalar").
//   2) Hareketsiz kişileri "Uzakta" yapar.
//   3) API'si çöktüğü için kaydı tazelenmeyen kişileri "çıktı" yapar; anı, son görüldükleri andır.
// İki API de bu turu yapar ama her değişikliği sadece biri alır (PresenceScripts.Sweep): iki kez yazılmaz, iki kez duyurulmaz.
//
// BackgroundService: .NET'in "uygulamayla birlikte başlayan, uygulamayla birlikte duran" görev sınıfı.
// Singleton olarak çalışır; bu yüzden sadece singleton servisler alır (presence store ve scope factory singleton).
// Veritabanına bakan servisler scoped; bu yüzden her tur için bir kapsam açılır.
//
// Uzakta süresi ŞİRKET AYARI (rapor ayarları, 10-60 dk). Her turda yeniden okunur: müdür değiştirince en geç
// 30 saniyede devreye girer. Geliştirmede Presence:AwayAfterMinutesOverride doluysa herkese o uygulanır.
//
// Raporlar: yeni uzaklaşanlara "uzakta" kaydı yazılır. Kaydın anı, kişinin SON HAREKETİDİR (tespit anı değil):
// 15 dakikalık bekleme süresi de uzakta geçmiştir; yoksa her uzaklaşmada raporda 15 dakika fazladan "aktif" görünürdü.
// Ofis ekranında "Uzakta" yine süre dolunca görünür (o kural değişmedi).
public class AwayDetectionService(
    IPresenceStore presenceStore,
    IServiceScopeFactory scopeFactory,
    IOptions<PresenceOptions> presenceOptions,
    ILogger<AwayDetectionService> logger) : BackgroundService
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // PeriodicTimer: belirli aralıklarla "tık" üretir. Uygulama kapanırken stoppingToken iptal olur, döngü biter.
        using var timer = new PeriodicTimer(CheckInterval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await presenceStore.RefreshAsync();   // Önce tazele: aşağıda bir şey yavaşlasa da kişiler düşmesin

                await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
                IServiceProvider services = scope.ServiceProvider;

                (IReadOnlyDictionary<Guid, TimeSpan> byCompany, TimeSpan defaultAwayAfter) = await GetAwayThresholdsAsync(services, stoppingToken);
                PresenceSweep sweep = await presenceStore.SweepAsync(byCompany, defaultAwayAfter);

                List<LapsedUser> changedUsers = [.. sweep.Idle, .. sweep.Dropped];
                if (changedUsers.Count == 0)
                {
                    continue;
                }

                // Rapor kaydı (hata olursa ActivityRecorder kayda yazar, yayın yine yapılır)
                ActivityRecorder activityRecorder = services.GetRequiredService<ActivityRecorder>();
                List<ActivityChange> changes =
                [
                    .. sweep.Idle.Select(u => new ActivityChange(u.CompanyId, u.UserId, ActivityState.Away, u.Since)),
                    .. sweep.Dropped.Select(u => new ActivityChange(u.CompanyId, u.UserId, ActivityState.Offline, u.Since))
                ];
                await activityRecorder.RecordManyAsync(changes, stoppingToken);

                // Şirket şirket yayınla. Uzaklaşan "Uzakta", düşen "Çevrimdışı" görünür; bugün izinli olan "İzinli" kalır.
                PresenceService presenceService = services.GetRequiredService<PresenceService>();

                foreach (IGrouping<Guid, LapsedUser> company in changedUsers.GroupBy(u => u.CompanyId))
                {
                    List<Guid> userIds = company.Select(u => u.UserId).ToList();
                    await presenceService.BroadcastAsync(company.Key, userIds, stoppingToken);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // Bir turdaki hata görevi öldürmesin: kayda yaz, sonraki turda devam et
                logger.LogError(exception, "Uzakta kontrolü sırasında hata oluştu.");
            }
        }
    }

    // Geliştirme ayarı doluysa herkese o; değilse şirketlerin kendi ayarı (listede olmayan şirkete varsayılan 15 dk)
    private async Task<(IReadOnlyDictionary<Guid, TimeSpan> ByCompany, TimeSpan Default)> GetAwayThresholdsAsync(
        IServiceProvider services,
        CancellationToken cancellationToken)
    {
        int? overrideMinutes = presenceOptions.Value.AwayAfterMinutesOverride;
        if (overrideMinutes is > 0)
        {
            return (new Dictionary<Guid, TimeSpan>(), TimeSpan.FromMinutes(overrideMinutes.Value));
        }

        IActivityReadService activityReadService = services.GetRequiredService<IActivityReadService>();
        IReadOnlyDictionary<Guid, int> minutesByCompany = await activityReadService.GetAwayAfterMinutesByCompanyAsync(cancellationToken);

        Dictionary<Guid, TimeSpan> byCompany = minutesByCompany.ToDictionary(pair => pair.Key, pair => TimeSpan.FromMinutes(pair.Value));
        return (byCompany, TimeSpan.FromMinutes(ReportLimits.DefaultAwayAfterMinutes));
    }
}