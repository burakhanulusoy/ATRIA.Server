using Hangfire;
using Hangfire.Storage.Monitoring;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ATRIA.Infrastructure.Services.SystemHealth.Checks;

// Hangfire: işleri çalıştıran sunucu ayakta mı? Sunucu her 30 saniyede veritabanına "buradayım" yazar.
public class HangfireHealthCheck(JobStorage jobStorage) : IHealthCheck
{
    private static readonly TimeSpan MaxHeartbeatAge = TimeSpan.FromMinutes(2);

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        // Okuma arayüzü eşzamanlı; takılırsa 10 saniyelik sınır WaitAsync ile işler
        IList<ServerDto> servers = await Task.Run(() => jobStorage.GetMonitoringApi().Servers(), cancellationToken)
            .WaitAsync(cancellationToken);

        DateTime oldestAccepted = DateTime.UtcNow - MaxHeartbeatAge;
        bool isRunning = servers.Any(s => s.Heartbeat >= oldestAccepted);

        return isRunning
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("Çalışan bir Hangfire sunucusu yok.");
    }
}