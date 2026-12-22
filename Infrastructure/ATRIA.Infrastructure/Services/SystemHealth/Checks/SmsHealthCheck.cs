using ATRIA.Infrastructure.Options;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace ATRIA.Infrastructure.Services.SystemHealth.Checks;

// TurkeySMS: sunucusu cevap veriyor mu? SMS GÖNDERMEZ ve API anahtarını yollamaz; 500'ün altındaki her cevap "ayakta" demek.
// Geliştirmede (Sms:Provider "Log") SMS zaten kapalı: "Geliştirme modu" görünür.
public class SmsHealthCheck(IHttpClientFactory httpClientFactory, IOptions<SmsOptions> smsOptions) : IHealthCheck
{
    public const string HttpClientName = "sms-health";

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        if (smsOptions.Value.Provider != SmsProviders.TurkeySms)
        {
            var data = new Dictionary<string, object> { [SystemHealthChecker.DisabledKey] = true };
            return HealthCheckResult.Healthy("SMS kapalı (geliştirme modu).", data);
        }

        HttpClient client = httpClientFactory.CreateClient(HttpClientName);
        using HttpResponseMessage response = await client.GetAsync(
            smsOptions.Value.TurkeySms.BaseUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

        int statusCode = (int)response.StatusCode;
        return statusCode < 500
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy($"TurkeySMS {statusCode} hatası döndü.");
    }
}