using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Infrastructure.Options;
using ATRIA.Infrastructure.Services.Turnstile;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ATRIA.Infrastructure.Extensions;

// Turnstile doğrulayıcısının kaydı (işlem kaydı 5b). Ayar hatalıysa uygulama AÇILIŞTA durur:
//   - Geliştirme dışında Turnstile:Enabled false: açılmaz (canlıda bot doğrulaması kapatılamaz, kapalı unutulamaz)
//   - Açık ama Turnstile:SecretKey yok: açılmaz
//   - Geliştirme dışında Cloudflare'in test anahtarı: açılmaz (test anahtarı sahte token'ı kabul eder)
// Geliştirmede kapalıysa (Angular'ın giriş sayfasına kadar) DisabledTurnstileVerifier her isteği geçirir.
// Kararlar: proje notları, "Turnstile kararları (19 Aralık 2026)"; aç/kapa ayarı 22 Aralık 2026.
public static class TurnstileServiceRegistration
{
    // Cloudflare'in herkese açık test secret'ları "1x0000…", "2x0000…", "3x0000…" diye başlar
    private static readonly string[] TestSecretPrefixes = ["1x0000", "2x0000", "3x0000"];

    public static IServiceCollection AddTurnstileVerifier(
        this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        IConfigurationSection section = configuration.GetSection(TurnstileOptions.SectionName);
        services.Configure<TurnstileOptions>(section);

        TurnstileOptions options = section.Get<TurnstileOptions>() ?? new TurnstileOptions();

        if (!options.Enabled)
        {
            if (!environment.IsDevelopment())
            {
                throw new InvalidOperationException("Turnstile:Enabled sadece geliştirmede false olabilir.");
            }

            // Singleton: durum tutmuyor
            services.AddSingleton<ITurnstileVerifier, DisabledTurnstileVerifier>();
            return services;
        }

        if (string.IsNullOrWhiteSpace(options.SecretKey))
        {
            throw new InvalidOperationException("Secrets.json'da 'Turnstile:SecretKey' bulunamadı.");
        }

        if (!environment.IsDevelopment() && TestSecretPrefixes.Any(prefix => options.SecretKey.StartsWith(prefix, StringComparison.Ordinal)))
        {
            throw new InvalidOperationException("Turnstile:SecretKey Cloudflare'in test anahtarı; sadece geliştirmede kullanılabilir.");
        }

        // Tipli HttpClient: bağlantıları HttpClientFactory yönetir. Tekrar deneme yok: token tek kullanımlık.
        services.AddHttpClient<ITurnstileVerifier, CloudflareTurnstileVerifier>(client =>
        {
            client.BaseAddress = new Uri(options.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        });

        return services;
    }
}