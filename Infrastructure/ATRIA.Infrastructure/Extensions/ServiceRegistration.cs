using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Options;
using ATRIA.Infrastructure.Services.CurrentUser;
using ATRIA.Infrastructure.Services.Jwt;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ATRIA.Infrastructure.Extensions;

// Infrastructure katmanının servislerini DI'a kaydeder. Persistence'takiyle aynı mantık.
public static class ServiceRegistration
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        // IHttpContextAccessor'ı kullanılabilir yapar (ASP.NET Core bunu varsayılan olarak kaydetmez).
        services.AddHttpContextAccessor();

        // Scoped: her HTTP isteği için bir tane. İstek bitince atılır.
        services.AddScoped<ICurrentUserService, CurrentUserService>();

        // ---------- JWT (YENİ) ----------
        // Secrets.json'daki "JwtOptions" bölümünü JwtOptions sınıfına bağla; IOptions<JwtOptions> isteyen her yer bunu alır.
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddScoped<IJwtService, JwtService>();
        return services;
    }
}