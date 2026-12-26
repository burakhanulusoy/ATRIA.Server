using ATRIA.API.Hubs;
using ATRIA.Infrastructure.Options;
using ATRIA.Infrastructure.Services.Redis;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.StackExchangeRedis;

namespace ATRIA.API.Registrations;

// Canlı sinyaller (SignalR). Redis açıksa sinyaller Redis'ten geçer: kişi hangi API'ye bağlı olursa olsun haberi alır.
// Redis kapalıysa (Secrets.json'da Redis:Endpoint boş) her API sadece kendine bağlı kişilere gönderir; tek API'de yeterli.
public static class RealtimeRegistrations
{
    public static IServiceCollection AddRealtime(this IServiceCollection services, IConfiguration configuration)
    {
        // Süzgeç: açık bağlantıdaki her çağrıda oturum damgası kontrolü (Profilim P5)
        ISignalRServerBuilder signalR = services.AddSignalR(options => options.AddFilter<SessionStampHubFilter>());

        RedisConnectionOptions? redisSettings = configuration.GetSection(RedisConnectionOptions.SectionName).Get<RedisConnectionOptions>();
        if (redisSettings is not { IsEnabled: true })
        {
            return services;
        }

        signalR.AddStackExchangeRedis();

        // SignalR kendi bağlantısını açmasın, API'nin tek Redis bağlantısını kullansın
        services.AddOptions<RedisOptions>()
            .Configure<RedisConnection>((options, redis) => options.ConnectionFactory = _ => redis.GetForSignalsAsync());

        // En son kayıt geçerlidir: hazır sınıfın yerine Redis kapalıyken hata vermeyen hâli
        services.AddSingleton(typeof(HubLifetimeManager<>), typeof(SafeRedisHubLifetimeManager<>));

        return services;
    }
}