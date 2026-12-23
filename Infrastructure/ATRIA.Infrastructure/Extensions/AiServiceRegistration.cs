using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Infrastructure.Options;
using ATRIA.Infrastructure.Services.Ai;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ATRIA.Infrastructure.Extensions;

// Yapay zekâ servisinin kaydı. Hangisi çalışacağı Ai:Provider ayarından seçilir. Ayar hatalıysa uygulama AÇILIŞTA durur:
//   - Geliştirme dışında "Fake": müşteriye hazır cevap gösterilmesin diye açılmaz
//   - Bilinmeyen servis adı: açılmaz
public static class AiServiceRegistration
{
    public static IServiceCollection AddAiProvider(
        this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        AiOptions options = configuration.GetSection(AiOptions.SectionName).Get<AiOptions>()
            ?? throw new InvalidOperationException("appsettings'te 'Ai' bölümü bulunamadı.");

        switch (options.Provider)
        {
            case AiProviders.Fake:
                if (!environment.IsDevelopment())
                {
                    throw new InvalidOperationException("Ai:Provider 'Fake' sadece geliştirmede kullanılabilir.");
                }

                services.AddSingleton<FakeAiProvider>();
                services.AddSingleton<IAiProvider>(provider => provider.GetRequiredService<FakeAiProvider>());
                services.AddSingleton<IAiTestSwitch>(provider => provider.GetRequiredService<FakeAiProvider>());
                break;

            case AiProviders.OpenAi:
                services.AddHttpClient<IAiProvider, OpenAiProvider>(client =>
                {
                    client.BaseAddress = new Uri(options.BaseUrl);
                    client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
                });
                break;

            default:
                throw new InvalidOperationException(
                    $"Ai:Provider '{options.Provider}' tanınmıyor. Geçerli değerler: '{AiProviders.Fake}', '{AiProviders.OpenAi}'.");
        }

        return services;
    }
}