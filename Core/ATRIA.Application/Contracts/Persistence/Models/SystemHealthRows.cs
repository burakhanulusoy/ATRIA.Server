using ATRIA.Domain.Enums;

namespace ATRIA.Application.Contracts.Persistence.Models;

// Sistem durumu ekranının geçmişi için gereken sütunlar
public record HealthSampleRow(MonitoredService Service, DateTime CheckedAt, ServiceHealthStatus Status, int ResponseMs);