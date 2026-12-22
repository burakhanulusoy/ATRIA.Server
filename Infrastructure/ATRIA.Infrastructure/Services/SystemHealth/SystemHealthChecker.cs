using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.SystemHealth.Helpers;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ATRIA.Infrastructure.Services.SystemHealth;

// .NET Health Checks'i çalıştırır ve sonucu bizim durumlarımıza çevirir. Kontroller aynı anda çalışır,
// süreyi ve hataları HealthCheckService ölçer. Her kontrolün adı MonitoredService değeridir.
public class SystemHealthChecker(HealthCheckService healthCheckService) : ISystemHealthChecker
{
    // Kontrol "bilerek kapalı" demek isterse sonucuna bu anahtarı koyar (geliştirmede SMS)
    public const string DisabledKey = "disabled";

    public async Task<IReadOnlyList<ServiceCheckOutcome>> CheckAllAsync(CancellationToken cancellationToken = default)
    {
        HealthReport report = await healthCheckService.CheckHealthAsync(cancellationToken);

        var outcomes = new List<ServiceCheckOutcome>();
        foreach (MonitoredService service in Enum.GetValues<MonitoredService>())
        {
            if (report.Entries.TryGetValue(service.ToString(), out HealthReportEntry entry))
            {
                outcomes.Add(ToOutcome(service, entry));
            }
        }

        return outcomes;
    }

    private static ServiceCheckOutcome ToOutcome(MonitoredService service, HealthReportEntry entry)
    {
        int responseMs = Math.Max((int)Math.Round(entry.Duration.TotalMilliseconds), 1);

        if (entry.Data.ContainsKey(DisabledKey))
        {
            return new ServiceCheckOutcome(service, ServiceHealthStatus.Disabled, 0, null);
        }

        if (entry.Status != HealthStatus.Healthy)
        {
            return new ServiceCheckOutcome(service, ServiceHealthStatus.Down, responseMs, DescribeError(entry));
        }

        ServiceHealthStatus status = entry.Duration > SystemHealthRules.SlowThreshold(service)
            ? ServiceHealthStatus.Slow
            : ServiceHealthStatus.Healthy;

        return new ServiceCheckOutcome(service, status, responseMs, null);
    }

    private static string DescribeError(HealthReportEntry entry)
    {
        if (entry.Exception is OperationCanceledException)
        {
            return $"{SystemHealthRules.CheckTimeout.TotalSeconds:0} saniyede cevap gelmedi.";
        }

        return entry.Exception?.Message ?? entry.Description ?? "Bilinmeyen hata";
    }
}