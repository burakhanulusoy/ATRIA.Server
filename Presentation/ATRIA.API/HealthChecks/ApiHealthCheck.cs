using Microsoft.Extensions.Diagnostics.HealthChecks;
using System.Net;

namespace ATRIA.API.HealthChecks;

// API: kendi /health/live adresine istek atar. 500'ün altındaki her cevap Kestrel'in çalıştığını gösterir.
public class ApiHealthCheck(LocalApiProbe probe) : IHealthCheck
{
    public const string LivePath = "/health/live";

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        HttpStatusCode statusCode = await probe.SendAsync(HttpMethod.Get, LivePath, cancellationToken);

        return (int)statusCode < 500
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy($"API {(int)statusCode} döndü.");
    }
}