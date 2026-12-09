using ATRIA.Persistence.Context;
using ATRIA.Persistence.Interceptors;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ATRIA.Persistence.Extensions;

// Persistence katmanının servislerini DI'a kaydeder. Program.cs'ten tek satırla çağrılır:
//   builder.Services.AddPersistenceServices(builder.Configuration);
// Böylece Program.cs Persistence'ın içini bilmez; her katman kendi kaydını kendisi yapar.
public static class ServiceRegistration
{
    public static IServiceCollection AddPersistenceServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Interceptor durum (state) tutmuyor; uygulama boyunca tek bir tane yeterli (Singleton).
        services.AddSingleton<AuditInterceptor>();

        // (sp, options): sp = servis sağlayıcı. Interceptor'ı "new" ile değil DI'dan alıyoruz;
        // ileride interceptor'a bir servis lazım olursa (örn. işlemi yapan kullanıcı) buraya dokunmadan eklenebilir.
        services.AddDbContext<AppDbContext>((sp, options) =>
        {
            options.UseNpgsql(configuration.GetConnectionString("PostgreSql"));
            options.AddInterceptors(sp.GetRequiredService<AuditInterceptor>());
        });

        // Repository'ler, UnitOfWork ve Identity kaydı ilgili adımlarda buraya eklenecek.
        return services;
    }
}