using ATRIA.Application.Constants;
using System.Security.Claims;

namespace ATRIA.API.Middlewares;

// ============================== GEÇİCİ ==============================
// Giriş (JWT) yazılana kadar endpoint'leri deneyebilmek için. SADECE Development'ta çalışır (Program.cs'te öyle ekliyoruz).
// İstekte gerçek kullanıcı yoksa, Secrets.json'daki test şirketiyle sahte bir kullanıcı oluşturup HttpContext.User'a koyar.
// Bu, JWT middleware'inin yapacağı işin taklidi: CurrentUserService ve şirket filtresi farkı anlamaz, aynen çalışır.
// GİRİŞ ADIMINDA BU DOSYA VE Program.cs'teki satırı SİLİNECEK.
// ====================================================================
public class DevTestUserMiddleware(RequestDelegate next, IConfiguration configuration)
{
    public async Task InvokeAsync(HttpContext context)
    {
        string? companyId = configuration["DevTestUser:CompanyId"];
        bool hasRealUser = context.User.Identity != null && context.User.Identity.IsAuthenticated;

        if (!hasRealUser && !string.IsNullOrEmpty(companyId))
        {
            // Token'ın içinde olacak claim'lerin aynısı: kullanıcı Id'si ve şirket Id'si.
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, Guid.Empty.ToString()),
                new Claim(ClaimNames.CompanyId, companyId)
            };

            // "DevTest": kimlik türü. Boş bırakılırsa .NET kullanıcıyı "giriş yapmamış" sayar.
            var identity = new ClaimsIdentity(claims, "DevTest");
            context.User = new ClaimsPrincipal(identity);
        }

        // İsteği zincirdeki bir sonraki adıma gönder.
        await next(context);
    }
}