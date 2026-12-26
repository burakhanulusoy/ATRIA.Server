using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Options;
using ATRIA.Infrastructure.Options;
using ATRIA.Infrastructure.Services.Presence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ATRIA.Infrastructure.Extensions;

// Canlı durum (kim çevrimiçi, kim uzakta). Redis açıksa ortak defter, kapalıysa API'nin kendi belleği.
// Singleton: bağlantı bilgisi uygulama çalıştığı sürece tek yerde tutulmalı.
public static class PresenceServiceRegistration
{
    public static IServiceCollection AddPresence(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<PresenceOptions>(configuration.GetSection(PresenceOptions.SectionName));
        services.AddSingleton<InMemoryPresenceStore>();

        RedisConnectionOptions? redisSettings = configuration.GetSection(RedisConnectionOptions.SectionName).Get<RedisConnectionOptions>();
        if (redisSettings is { IsEnabled: true })
        {
            services.AddSingleton<IPresenceStore, RedisPresenceStore>();
        }
        else
        {
            services.AddSingleton<IPresenceStore>(provider => provider.GetRequiredService<InMemoryPresenceStore>());
        }

        return services;
    }
}