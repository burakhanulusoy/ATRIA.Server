using ATRIA.Domain.Enums;

namespace ATRIA.Application.Contracts.Infrastructure;

// Bütün servislere bir kez bakar (.NET Health Checks). Hata fırlatmaz: cevap vermeyen servis Down olarak döner.
public interface ISystemHealthChecker
{
    Task<IReadOnlyList<ServiceCheckOutcome>> CheckAllAsync(CancellationToken cancellationToken = default);
}

public record ServiceCheckOutcome(MonitoredService Service, ServiceHealthStatus Status, int ResponseMs, string? Error);