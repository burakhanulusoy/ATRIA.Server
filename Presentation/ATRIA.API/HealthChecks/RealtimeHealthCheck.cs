using Microsoft.Extensions.Diagnostics.HealthChecks;
using System.Net;

namespace ATRIA.API.HealthChecks;

// SignalR: hub'ın bağlantı kapısını (negotiate) token'sız çalar. Beklenen cevap 401 "önce giriş yap":
// hub ayakta ve korumalı demek. Başka bir cevap (404, 500) hub'ın çalışmadığını gösterir.
public class RealtimeHealthCheck(LocalApiProbe probe) : IHealthCheck
{
    private const string NegotiatePath = "/hubs/app/negotiate?negotiateVersion=1";

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        HttpStatusCode statusCode = await probe.SendAsync(HttpMethod.Post, NegotiatePath, cancellationToken);

        return statusCode == HttpStatusCode.Unauthorized
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy($"Canlı bağlantı kapısı {(int)statusCode} döndü.");
    }
}