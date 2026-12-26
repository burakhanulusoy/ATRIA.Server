using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Reports.Services;
using ATRIA.Domain.Enums;

namespace ATRIA.API.BackgroundServices;

// Bu API açılırken ve kapanırken aktiflik oturumlarını kapatır (raporlar yanlış uzun "çevrimiçi" göstermesin).
//
// Kapanış (düzgün durdurma, örneğin yeni sürüm yükleme): SADECE bu API'ye bağlı olan ve başka API'de açık sekmesi
//   olmayan kişilere "çıktı" yazılır. Kestrel bu servisten ÖNCE durur; bağlantısı düzgün kapanan kişiye AppHub zaten
//   "çıktı" yazmıştır. Burada sadece geride kalanlar olur.
// Açılış: son kaydı "çıktı" olmayan ama hiçbir API'de çevrimiçi görünmeyen kişilere açılış anıyla "çıktı" yazılır.
//   Bütün API'ler kapalıyken geçen süre çevrimiçi sayılır (15 Aralık 2026 kararı; çökme nadir).
// API çalışırken BAŞKA bir API çökerse: AwayDetectionService 2 dakika içinde fark eder.
public class ActivitySessionService(
    IPresenceStore presenceStore,
    IServiceScopeFactory scopeFactory,
    ILogger<ActivitySessionService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
            IActivityReadService activityReadService = scope.ServiceProvider.GetRequiredService<IActivityReadService>();
            ActivityRecorder activityRecorder = scope.ServiceProvider.GetRequiredService<ActivityRecorder>();

            IReadOnlyList<OpenActivitySession> openSessions = await activityReadService.GetOpenSessionsAsync(cancellationToken);
            if (openSessions.Count == 0)
            {
                return;
            }

            List<Guid> companyIds = openSessions.Select(s => s.CompanyId).Distinct().ToList();
            IReadOnlySet<Guid>? onlineUserIds = await presenceStore.TryGetOnlineUserIdsAsync(companyIds);
            if (onlineUserIds is null)
            {
                // Kimin başka API'de çevrimiçi olduğu bilinmiyor: yanlışlıkla "çıktı" yazmaktansa dokunma
                logger.LogWarning("Redis'e ulaşılamadığı için açık aktiflik oturumlarına bakılamadı, sonraki açılışta bakılacak.");
                return;
            }

            DateTime now = DateTime.UtcNow;
            List<ActivityChange> changes = openSessions
                .Where(s => !onlineUserIds.Contains(s.UserId))
                .Select(s => new ActivityChange(s.CompanyId, s.UserId, ActivityState.Offline, now))
                .ToList();

            await activityRecorder.RecordManyAsync(changes, cancellationToken);
            logger.LogInformation("Açık kalan {Count} aktiflik oturumu kapatıldı.", changes.Count);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Açılışı engellemesin: rapor bir kişinin bir gününde fazla çevrimiçi gösterebilir, o kadar
            logger.LogError(exception, "Açık aktiflik oturumları kapatılamadı.");
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        try
        {
            IReadOnlyList<OnlineUser> wentOffline = await presenceStore.RemoveAllConnectionsAsync();
            if (wentOffline.Count == 0)
            {
                return;
            }

            await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
            ActivityRecorder activityRecorder = scope.ServiceProvider.GetRequiredService<ActivityRecorder>();

            DateTime now = DateTime.UtcNow;
            List<ActivityChange> changes = wentOffline
                .Select(u => new ActivityChange(u.CompanyId, u.UserId, ActivityState.Offline, now))
                .ToList();

            await activityRecorder.RecordManyAsync(changes, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Yazılamazsa bir sonraki açılış bu oturumları kapatır
            logger.LogError(exception, "Kapanışta aktiflik oturumları kapatılamadı.");
        }
    }
}