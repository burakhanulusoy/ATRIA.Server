using ATRIA.Application.Contracts.Persistence;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ATRIA.Infrastructure.Services.SystemHealth.Checks;

// PostgreSQL: küçük bir sorgu gönderip cevabını bekler. Ulaşamazsa hata fırlar, HealthCheckService "Unhealthy" yazar.
public class DatabaseHealthCheck(ISystemHealthStore healthStore) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        await healthStore.PingAsync(cancellationToken);
        return HealthCheckResult.Healthy();
    }
}