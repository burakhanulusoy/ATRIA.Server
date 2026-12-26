using ATRIA.Infrastructure.Options;
using ATRIA.Infrastructure.Services.Redis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ATRIA.Infrastructure.Extensions;

// Redis'in kaydı. Kurulumu: deploy/redis/docker-compose.yml
public static class RedisServiceRegistration
{
    public static IServiceCollection AddRedis(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RedisConnectionOptions>(configuration.GetSection(RedisConnectionOptions.SectionName));
        services.AddSingleton<RedisConnection>();   // Bütün API tek bağlantıyı paylaşır

        return services;
    }
}