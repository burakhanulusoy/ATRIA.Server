using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.SystemHealth.Helpers;
using ATRIA.Application.Features.SystemHealth.Services;
using ATRIA.Application.Options;
using ATRIA.Domain.Enums;
using ATRIA.Infrastructure.Services.SystemHealth;
using ATRIA.Infrastructure.Services.SystemHealth.Checks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ATRIA.Infrastructure.Extensions;

// Sistem durumunun kaydı (Y1). API ve SignalR kontrolleri API projesinde eklenir (SelfHealthRegistrations).
// Yeni servis  eklemek: MonitoredService'e değer, SystemHealthTexts'e metin, buraya bir AddServiceCheck satırı.
// Kararlar: proje notları, "Atria Yönetim paneli kararları (22 Aralık 2026)".
public static class SystemHealthServiceRegistration
{
    public static IServiceCollection AddSystemHealth(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<SystemHealthOptions>(configuration.GetSection(SystemHealthOptions.SectionName));

        services.AddSingleton<ISystemHealthChecker, SystemHealthChecker>();
        services.AddSingleton<SystemHealthMonitor>();              // Nöbetçi API servislere bakar, kesintileri takip eder
        services.AddScoped<SystemHealthReportBuilder>();
        services.AddSingleton<IBackgroundJobMonitor, HangfireJobMonitor>();

        services.AddSingleton<SmtpHealthCheck>();                  // Son girişin anını hatırlasın diye tek nesne
        services.AddHttpClient(SmsHealthCheck.HttpClientName)
            .RemoveAllLoggers();                                   // 5 dakikada bir istek log'u doldurmasın

        services.AddHealthChecks()
            .AddServiceCheck<DatabaseHealthCheck>(MonitoredService.Database)
            .AddServiceCheck<HangfireHealthCheck>(MonitoredService.BackgroundJobs)
            .AddServiceCheck<LiveKitHealthCheck>(MonitoredService.LiveKit)
            .AddServiceCheck<S3HealthCheck>(MonitoredService.Documents)
            .AddServiceCheck<AzureBlobHealthCheck>(MonitoredService.Photos)
            .AddServiceCheck<SmtpHealthCheck>(MonitoredService.Email)
            .AddServiceCheck<SmsHealthCheck>(MonitoredService.Sms)
            .AddServiceCheck<RedisHealthCheck>(MonitoredService.Redis)
            .AddServiceCheck<OpenAiHealthCheck>(MonitoredService.OpenAi);

        return services;
    }

    // Kontrolün adı servisin adı; 10 saniyede cevap gelmezse Down
    public static IHealthChecksBuilder AddServiceCheck<TCheck>(this IHealthChecksBuilder builder, MonitoredService service)
        where TCheck : class, IHealthCheck
    {
        return builder.AddCheck<TCheck>(service.ToString(), timeout: SystemHealthRules.CheckTimeout);
    }
}