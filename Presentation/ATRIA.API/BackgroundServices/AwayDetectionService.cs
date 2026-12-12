using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Realtime;
using ATRIA.Application.Options;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Options;

namespace ATRIA.API.BackgroundServices;

// API çalıştığı sürece arka planda dönen görev: her 30 saniyede hareketsiz kişileri "Uzakta" yapar.
// BackgroundService: .NET'in "uygulamayla birlikte başlayan, uygulamayla birlikte duran" görev sınıfı.
// Singleton olarak çalışır; bu yüzden sadece singleton servisler alır (presence store ve notifier singleton).
public class AwayDetectionService(
    IPresenceStore presenceStore,
    IOfficeNotifier officeNotifier,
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
                TimeSpan awayAfter = TimeSpan.FromMinutes(presenceOptions.Value.AwayAfterMinutes);
                IReadOnlyList<IdleUser> idleUsers = await presenceStore.MarkIdleUsersAsAwayAsync(awayAfter);

                foreach (IdleUser idle in idleUsers)
                {
                    await officeNotifier.PresenceChangedAsync(idle.CompanyId, idle.UserId, PresenceStatus.Away);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // Bir turdaki hata görevi öldürmesin: kayda yaz, sonraki turda devam et
                logger.LogError(exception, "Uzakta kontrolü sırasında hata oluştu.");
            }
        }
    }
}