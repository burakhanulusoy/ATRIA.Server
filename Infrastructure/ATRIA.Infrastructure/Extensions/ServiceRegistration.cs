using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Options;
using ATRIA.Infrastructure.Services.CurrentUser;
using ATRIA.Infrastructure.Services.Jwt;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;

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

        // ---------- JWT DOĞRULAMA (YENİ) ----------
        // Gelen her istekteki token'ı nasıl kontrol edeceğimizi söylüyoruz.
        // Ayarları Secrets.json'dan okuyoruz; yoksa uygulama açılırken net bir hata ver.
        JwtOptions jwtOptions = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
            ?? throw new InvalidOperationException("Secrets.json'da 'JwtOptions' bulunamadı.");

        // AddAuthentication: "bu uygulamada kimlik doğrulama JWT ile yapılır" (varsayılan yöntem Bearer).
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                // Token'daki bilgi adlarını (claim tiplerini) OLDUĞU GİBİ kullan, kendi kafana göre çevirme.
                // JwtService token'ı ClaimTypes.NameIdentifier, ClaimTypes.Role gibi adlarla yazıyor;
                // CurrentUserService de aynı adlarla okuyor. Bu ayar kapalı olmazsa .NET bazı adları dönüştürebilir
                // ve CurrentUserService bilgiyi bulamayabilir.
                options.MapInboundClaims = false;

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    // 1) Token'ı BİZ mi ürettik? (Issuer = "atria-api")
                    ValidateIssuer = true,
                    ValidIssuer = jwtOptions.Issuer,

                    // 2) Token BİZİM uygulamamız için mi? (Audience = "atria-client")
                    ValidateAudience = true,
                    ValidAudience = jwtOptions.Audience,

                    // 3) İmza doğru mu? Gizli anahtarla yeniden hesapla; tek harf değişmişse tutmaz → 401.
                    //    JwtService'te imzalarken kullandığımız anahtarın AYNISI.
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key)),

                    // 4) Süresi dolmuş mu?
                    ValidateLifetime = true,
                    // Varsayılan olarak .NET süre dolduktan sonra 5 dakika daha tolerans tanır.
                    // Sıfır yapıyoruz: 60 dakika dediysek tam 60 dakika.
                    ClockSkew = TimeSpan.Zero,

                    // Hangi claim "ad", hangisi "rol"? IsInRole() ve RequireRole() rolleri buradan okur.
                    NameClaimType = ClaimTypes.Name,
                    RoleClaimType = ClaimTypes.Role
                };
            });


        return services;
    }
}