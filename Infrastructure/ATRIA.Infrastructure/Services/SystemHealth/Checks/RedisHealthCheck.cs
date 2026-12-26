using ATRIA.Infrastructure.Services.Redis;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using StackExchange.Redis;

namespace ATRIA.Infrastructure.Services.SystemHealth.Checks;

// Redis: "ping" gönderir, "pong" cevabını bekler. Secrets.json'da adres yoksa kontrol kapalıdır.
public class RedisHealthCheck(RedisConnection redis) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        if (!redis.IsEnabled)
        {
            var data = new Dictionary<string, object> { [SystemHealthChecker.DisabledKey] = true };
            return HealthCheckResult.Healthy("Redis kapalı (adres yok).", data);
        }

        IConnectionMultiplexer connection = await redis.GetAsync(cancellationToken);
        if (!connection.IsConnected)
        {
            return HealthCheckResult.Unhealthy("Redis'e bağlanılamıyor (kapalı ya da parola yanlış).");
        }

        await connection.GetDatabase().PingAsync();
        return HealthCheckResult.Healthy();
    }
}