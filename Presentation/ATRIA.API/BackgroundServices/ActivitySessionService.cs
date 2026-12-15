using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Reports.Services;
using ATRIA.Domain.Enums;

namespace ATRIA.API.BackgroundServices;

// Sunucu açılırken ve kapanırken aktiflik oturumlarını kapatır (raporlar yanlış uzun "çevrimiçi" göstermesin).
//
// Kapanış (düzgün durdurma, örneğin yeni sürüm yükleme): o an bağlı herkese "çıktı" yazılır.
//   Kestrel bu servisten ÖNCE durur; bağlantısı düzgün kapanan kişiye AppHub zaten "çıktı" yazmıştır ve
//   bellekten silinmiştir. Burada sadece hâlâ bellekte görünenler kalır.
// Açılış (çökme sonrası): son kaydı "çıktı" olmayan herkese açılış anıyla "çıktı" yazılır. Sunucunun ne zaman
//   çöktüğü bilinmediği için kapalı kalınan süre çevrimiçi sayılır (15 Aralık 2026 kararı; çökme nadir).
//   Açılış, Kestrel bağlantı kabul etmeden önce çalışır: yeni "aktif" kayıtlarıyla karışmaz.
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

            DateTime now = DateTime.UtcNow;
            List<ActivityChange> changes = openSessions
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
            IReadOnlyList<OnlineUser> onlineUsers = await presenceStore.GetAllOnlineUsersAsync();
            if (onlineUsers.Count == 0)
            {
                return;
            }

            await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
            ActivityRecorder activityRecorder = scope.ServiceProvider.GetRequiredService<ActivityRecorder>();

            DateTime now = DateTime.UtcNow;
            List<ActivityChange> changes = onlineUsers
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