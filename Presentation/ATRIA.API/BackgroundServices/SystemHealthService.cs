using ATRIA.Application.Features.SystemHealth.Helpers;
using ATRIA.Application.Features.SystemHealth.Services;

namespace ATRIA.API.BackgroundServices;

// 5 dakikada bir servislere bakan görev (Sistem durumu, Y1). Bilerek Hangfire işi DEĞİL:
// Hangfire ya da veritabanı bozulduğunda da kontrol ve uyarı e-postası çalışmaya devam etmeli.
public class SystemHealthService(SystemHealthMonitor monitor, ILogger<SystemHealthService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(SystemHealthRules.StartupDelay, stoppingToken);

        using var timer = new PeriodicTimer(SystemHealthRules.CheckInterval);
        do
        {
            try
            {
                await monitor.TryRunAsync(TimeSpan.Zero, stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // Bir turdaki hata görevi öldürmesin
                logger.LogError(exception, "Servis kontrolü sırasında hata oluştu.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}