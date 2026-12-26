using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Infrastructure.Options;
using ATRIA.Infrastructure.Services.Redis;
using ATRIA.Infrastructure.Services.Shared;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ATRIA.Infrastructure.Extensions;

// Redis'in kaydı ve API'lerin ortak kısa ömürlü bilgileri (ISharedStore). Kurulumu: deploy/redis/docker-compose.yml
public static class RedisServiceRegistration
{
    public static IServiceCollection AddRedis(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RedisConnectionOptions>(configuration.GetSection(RedisConnectionOptions.SectionName));
        services.AddSingleton<RedisConnection>();   // Bütün API tek bağlantıyı paylaşır

        services.AddMemoryCache();
        services.AddSingleton<InMemorySharedStore>();

        RedisConnectionOptions? settings = configuration.GetSection(RedisConnectionOptions.SectionName).Get<RedisConnectionOptions>();
        if (settings is { IsEnabled: true })
        {
            services.AddSingleton<ISharedStore, RedisSharedStore>();
        }
        else
        {
            services.AddSingleton<ISharedStore>(provider => provider.GetRequiredService<InMemorySharedStore>());
        }

        return services;
    }
}