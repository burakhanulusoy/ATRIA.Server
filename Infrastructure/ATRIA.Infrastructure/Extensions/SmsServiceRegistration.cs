using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Infrastructure.Options;
using ATRIA.Infrastructure.Services.Sms;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ATRIA.Infrastructure.Extensions;

// Doğrulama kodu göndericisinin kaydı. Hangisi çalışacağı Sms:Provider ayarından seçilir.
// Ayar hatalıysa uygulama AÇILIŞTA durur: kod gönderilemediğini ilk kullanıcı değil, biz görürüz.
//   - Geliştirme dışında "Log": kodlar log'a düşmesin diye açılmaz
//   - "TurkeySms" ve Secrets.json'da Sms:TurkeySms:ApiKey yok: açılmaz
//   - Bilinmeyen sağlayıcı adı: açılmaz
// Kararlar: proje notları, "Profilim P2 kararları (18 Aralık 2026)".
public static class SmsServiceRegistration
{
    public static IServiceCollection AddVerificationCodeSender(
        this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        IConfigurationSection section = configuration.GetSection(SmsOptions.SectionName);
        services.Configure<SmsOptions>(section);

        SmsOptions options = section.Get<SmsOptions>()
            ?? throw new InvalidOperationException("appsettings'te 'Sms' bölümü bulunamadı.");

        switch (options.Provider)
        {
            case SmsProviders.Log:
                if (!environment.IsDevelopment())
                {
                    throw new InvalidOperationException("Sms:Provider 'Log' sadece geliştirmede kullanılabilir.");
                }

                // Singleton: durum tutmuyor
                services.AddSingleton<IVerificationCodeSender, LogCodeSender>();
                break;

            case SmsProviders.TurkeySms:
                if (string.IsNullOrWhiteSpace(options.TurkeySms.ApiKey))
                {
                    throw new InvalidOperationException("Secrets.json'da 'Sms:TurkeySms:ApiKey' bulunamadı.");
                }

                // Tipli HttpClient: bağlantıları .NET'in HttpClientFactory'si yönetir (her istekte yeni bağlantı açılmaz)
                services.AddHttpClient<IVerificationCodeSender, TurkeySmsCodeSender>(client =>
                {
                    client.BaseAddress = new Uri(options.TurkeySms.BaseUrl);
                    client.Timeout = TimeSpan.FromSeconds(options.TurkeySms.TimeoutSeconds);
                });
                break;

            default:
                throw new InvalidOperationException(
                    $"Sms:Provider '{options.Provider}' tanınmıyor. Geçerli değerler: '{SmsProviders.Log}', '{SmsProviders.TurkeySms}'.");
        }

        return services;
    }
}