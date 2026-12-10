using ATRIA.Application.Contracts.Persistence;
using ATRIA.Persistence.Context;
using ATRIA.Persistence.Interceptors;
using ATRIA.Persistence.Repositories;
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


        // ---------- REPOSITORY VE UNITOFWORK (YENİ) ----------
        // typeof(IRepository<>): "<>" boş = her tip için. Handler IRepository<Department> isterse
        // DI kendisi GenericRepository<Department> oluşturup verir. Her tablo için ayrı kayıt yazmıyoruz.
        // Scoped: bir HTTP isteği boyunca aynı nesne; böylece repository'ler ve UnitOfWork aynı context'i paylaşır.
        services.AddScoped(typeof(IRepository<>), typeof(GenericRepository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();






        return services;
    }
}