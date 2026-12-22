using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Infrastructure.Options;
using ATRIA.Infrastructure.Services.LiveKit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Text;

namespace ATRIA.Infrastructure.Extensions;

// LiveKit'in kaydı. Hangi LiveKit'in kullanılacağını LiveKit:UseCloud seçer:
//   false (varsayılan): bilgisayardaki LiveKit (Docker)
//   true:               LiveKit Cloud (adres, anahtar ve gizli anahtar Secrets.json'daki LiveKit:Cloud bölümünden)
// Seçim BURADA yapılır; LiveKitService ve toplantı / arama kodu hangisinin çalıştığını bilmez.
// Seçilen tarafın bilgisi eksik ya da hatalıysa uygulama AÇILIŞTA durur (ilk toplantıda değil).
// Kararlar: proje notları, "LiveKit Cloud kararları (22 Aralık 2026)".
public static class LiveKitServiceRegistration
{
    private const int MinSecretBytes = 32;   // LiveKit kütüphanesinin sınırı (256 bit)

    public static IServiceCollection AddLiveKit(this IServiceCollection services, IConfiguration configuration)
    {
        IConfigurationSection section = configuration.GetSection(LiveKitOptions.SectionName);

        LiveKitOptions options = section.Get<LiveKitOptions>()
            ?? throw new InvalidOperationException("appsettings'te 'LiveKit' bölümü bulunamadı.");

        if (options.UseCloud)
        {
            ValidateCloud(options.Cloud);
        }
        else
        {
            ValidateLocal(options);
        }

        services.Configure<LiveKitOptions>(section);
        services.PostConfigure<LiveKitOptions>(ApplyCloud);

        // Singleton: LiveKit istemcisi durum tutmaz, bir kez kurulur ve paylaşılır.
        services.AddSingleton<ILiveKitService, LiveKitService>();

        return services;
    }

    // Cloud açıksa adres ve anahtarların yerine Cloud'unkileri koyar
    private static void ApplyCloud(LiveKitOptions options)
    {
        if (!options.UseCloud)
        {
            return;
        }

        // Tek adres iki iş görür: tarayıcı wss:// ile bağlanır, API aynı adrese https:// ile komut gönderir
        string host = new Uri(options.Cloud.Url.Trim()).Host;
        options.ClientUrl = $"wss://{host}";
        options.ServerUrl = $"https://{host}";
        options.ApiKey = options.Cloud.ApiKey.Trim();
        options.ApiSecret = options.Cloud.ApiSecret.Trim();
    }

    private static void ValidateCloud(LiveKitCloudOptions cloud)
    {
        if (!Uri.TryCreate(cloud.Url.Trim(), UriKind.Absolute, out Uri? url) || url.Scheme != "wss")
        {
            throw new InvalidOperationException(
                "LiveKit:UseCloud açık ama Secrets.json'daki 'LiveKit:Cloud:Url' yok ya da hatalı. Biçimi: wss://proje-adi.livekit.cloud");
        }

        if (string.IsNullOrWhiteSpace(cloud.ApiKey) || string.IsNullOrWhiteSpace(cloud.ApiSecret))
        {
            throw new InvalidOperationException(
                "LiveKit:UseCloud açık ama Secrets.json'da 'LiveKit:Cloud:ApiKey' ya da 'LiveKit:Cloud:ApiSecret' yok.");
        }

        // En sık hata: anahtar ile gizli anahtarın yer değiştirmesi (anahtar kısa, gizli anahtar uzun)
        if (Encoding.UTF8.GetByteCount(cloud.ApiSecret.Trim()) < MinSecretBytes)
        {
            throw new InvalidOperationException(
                "'LiveKit:Cloud:ApiSecret' çok kısa. ApiKey ile ApiSecret yer değiştirmiş olabilir.");
        }
    }

    private static void ValidateLocal(LiveKitOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.ServerUrl) || string.IsNullOrWhiteSpace(options.ClientUrl))
        {
            throw new InvalidOperationException("appsettings.json'da LiveKit:ServerUrl ve LiveKit:ClientUrl dolu olmalı.");
        }

        if (string.IsNullOrWhiteSpace(options.ApiKey) || string.IsNullOrWhiteSpace(options.ApiSecret))
        {
            throw new InvalidOperationException("LiveKit:ApiKey (appsettings.json) ve LiveKit:ApiSecret (Secrets.json) dolu olmalı.");
        }
    }
}