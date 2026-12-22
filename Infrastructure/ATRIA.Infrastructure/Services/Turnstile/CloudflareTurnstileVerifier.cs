using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net;
using System.Text.Json.Serialization;

namespace ATRIA.Infrastructure.Services.Turnstile;

// Turnstile token'ını Cloudflare'in Siteverify adresine sorar (işlem kaydı 5b).
// Tipli HttpClient: adres ve 5 saniyelik zaman aşımı TurnstileServiceRegistration'da.
// Token tek kullanımlık ve 5 dakika geçerli; Cloudflare ikinci kullanımı reddeder. Secret ve token log'a yazılmaz.
public class CloudflareTurnstileVerifier(
    HttpClient httpClient,
    IOptions<TurnstileOptions> options,
    ILogger<CloudflareTurnstileVerifier> logger) : ITurnstileVerifier
{
    private const string SiteverifyPath = "/turnstile/v0/siteverify";
    private const int MaxTokenLength = 2048;   // Cloudflare'in token sınırı; daha uzunu sormadan reddedilir

    public async Task<TurnstileVerdict> VerifyAsync(string? token, string? remoteIp, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return TurnstileVerdict.Missing;
        }

        if (token.Length > MaxTokenLength)
        {
            return TurnstileVerdict.Rejected;
        }

        var form = new Dictionary<string, string>
        {
            ["secret"] = options.Value.SecretKey,
            ["response"] = token
        };

        // Bu bilgisayardan gelen istekte (geliştirme) IP gönderilmez: Cloudflare için anlamsız
        if (remoteIp is not null && IPAddress.TryParse(remoteIp, out IPAddress? address) && !IPAddress.IsLoopback(address))
        {
            form["remoteip"] = remoteIp;
        }

        try
        {
            using HttpResponseMessage response = await httpClient.PostAsync(SiteverifyPath, new FormUrlEncodedContent(form), cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Turnstile Siteverify {StatusCode} döndü", (int)response.StatusCode);
                return TurnstileVerdict.Unavailable;
            }

            SiteverifyResponse? result = await response.Content.ReadFromJsonAsync<SiteverifyResponse>(cancellationToken);
            if (result?.Success == true)
            {
                return TurnstileVerdict.Passed;
            }

            string[] errorCodes = result?.ErrorCodes ?? [];

            // Cloudflare'in kendi hatası: kullanıcının suçu değil
            if (errorCodes.Contains("internal-error"))
            {
                logger.LogWarning("Turnstile Siteverify iç hata döndü");
                return TurnstileVerdict.Unavailable;
            }

            // Yanlış secret: bizim ayar hatamız, her istek reddedilir; log'da hemen görünsün
            if (errorCodes.Contains("invalid-input-secret") || errorCodes.Contains("missing-input-secret"))
            {
                logger.LogError("Turnstile secret key geçersiz. Turnstile:SecretKey ayarını kontrol edin.");
            }
            else
            {
                logger.LogInformation("Turnstile token'ı reddetti: {ErrorCodes}", string.Join(", ", errorCodes));
            }

            return TurnstileVerdict.Rejected;
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Turnstile Siteverify {Seconds} saniyede cevap vermedi", options.Value.TimeoutSeconds);
            return TurnstileVerdict.Unavailable;
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Turnstile Siteverify'a ulaşılamadı");
            return TurnstileVerdict.Unavailable;
        }
    }

    // Cloudflare'in cevabı: { "success": true, "error-codes": [], "hostname": "...", ... }; bize iki alan yeter
    private sealed class SiteverifyResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("error-codes")]
        public string[]? ErrorCodes { get; set; }
    }
}