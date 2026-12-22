using ATRIA.API.BackgroundServices;
using ATRIA.API.HealthChecks;
using ATRIA.Domain.Enums;
using ATRIA.Infrastructure.Extensions;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

namespace ATRIA.API.Registrations;

// Sistem durumunun API projesindeki parçası (Y1): kendini kontrol (API, SignalR), 5 dakikalık görev ve /health/live adresi.
public static class SelfHealthRegistrations
{
    public static IServiceCollection AddSelfHealth(this IServiceCollection services)
    {
        services.AddSingleton<LocalApiProbe>();
        services.AddHttpClient(LocalApiProbe.HttpClientName)
            .RemoveAllLoggers()
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                AllowAutoRedirect = false,
                // Sadece kendi adresimize gidiyor; sunucu yalnız https dinliyorsa sertifika "localhost" adına olmayabilir
                ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
            });

        services.AddHealthChecks()
            .AddServiceCheck<ApiHealthCheck>(MonitoredService.Api)
            .AddServiceCheck<RealtimeHealthCheck>(MonitoredService.Realtime);

        services.AddHostedService<SystemHealthService>();
        return services;
    }

    // GET /health/live: "uygulama ayakta mı?" Hiçbir servise bakmaz, hiçbir bilgi vermez, sadece "Healthy" yazar.
    // Canlıda dışarıdan izleme servisi de bu adrese bakacak.
    public static void MapSelfHealth(this IEndpointRouteBuilder app)
    {
        app.MapHealthChecks(ApiHealthCheck.LivePath, new HealthCheckOptions { Predicate = _ => false })
            .AllowAnonymous()
            .DisableRateLimiting();
    }
}