using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Services;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ATRIA.Infrastructure.Services.SystemHealth.Checks;

// OpenAI: ayakta mı, anahtarı kabul ediyor mu? Ücretsiz istek; bakiyeyi göstermez (onu gerçek istekler fark eder).
// Test modunda ya da henüz anahtar yokken kontrol kapalıdır.
public class OpenAiHealthCheck(IAiProvider provider, AiConfiguration configuration, AiStatusMonitor status) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        AiKey? key = provider.IsTestMode ? null : await configuration.GetKeyAsync();
        if (key is null)
        {
            var data = new Dictionary<string, object> { [SystemHealthChecker.DisabledKey] = true };
            return HealthCheckResult.Healthy("Yapay zekâ kapalı (test modu ya da anahtar yok).", data);
        }

        try
        {
            await provider.CheckKeyAsync(key.Value, cancellationToken);
            await status.RecordCheckAsync(null, DateTime.UtcNow);
            return HealthCheckResult.Healthy();
        }
        catch (AiProviderException exception) when (exception.Kind == AiFailureKind.Busy)
        {
            return HealthCheckResult.Healthy();   // Yoğun ama ayakta
        }
        catch (AiProviderException exception)
        {
            await status.RecordCheckAsync(exception.Kind == AiFailureKind.InvalidKey ? AiFailureKind.InvalidKey : AiFailureKind.Unavailable, DateTime.UtcNow);
            return HealthCheckResult.Unhealthy(AiTexts.ForFailure(exception.Kind, null));
        }
        catch (OperationCanceledException)
        {
            // 10 saniyede cevap gelmedi; sonucu Sistem durumu yazar
            await status.RecordCheckAsync(AiFailureKind.Unavailable, DateTime.UtcNow);
            throw;
        }
    }
}