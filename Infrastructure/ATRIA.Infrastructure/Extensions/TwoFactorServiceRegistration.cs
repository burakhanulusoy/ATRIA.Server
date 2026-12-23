using ATRIA.Application.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ATRIA.Infrastructure.Extensions;

// İki adımlı girişin ayarı. Geliştirme dışında TwoFactor:Enabled false ise uygulama AÇILIŞTA durur:
// canlıda kod adımı kapatılamaz, kapalı unutulamaz (Turnstile'daki gibi).
public static class TwoFactorServiceRegistration
{
    public static IServiceCollection AddTwoFactorSettings(
        this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        IConfigurationSection section = configuration.GetSection(TwoFactorOptions.SectionName);
        services.Configure<TwoFactorOptions>(section);

        TwoFactorOptions options = section.Get<TwoFactorOptions>() ?? new TwoFactorOptions();
        if (!options.Enabled && !environment.IsDevelopment())
        {
            throw new InvalidOperationException("TwoFactor:Enabled sadece geliştirmede false olabilir.");
        }

        return services;
    }
}