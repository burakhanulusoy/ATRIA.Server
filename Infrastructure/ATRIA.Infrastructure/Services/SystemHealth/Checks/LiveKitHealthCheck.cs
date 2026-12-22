using ATRIA.Application.Contracts.Infrastructure;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ATRIA.Infrastructure.Services.SystemHealth.Checks;

// LiveKit: o an hangisi seçiliyse (Docker ya da Cloud). Anahtar yanlışsa da hata döner.
public class LiveKitHealthCheck(ILiveKitService liveKit) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        await liveKit.PingAsync(cancellationToken);
        return HealthCheckResult.Healthy();
    }
}