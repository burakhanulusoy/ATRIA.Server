using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace ATRIA.Infrastructure.Services.CurrentUser;

// İstekteki token'dan kullanıcı bilgilerini okur.
// Token'ı JWT middleware'i zaten doğrulayıp HttpContext.User'a koymuş oluyor; biz sadece okuyoruz.
//
// Primary constructor: "(IHttpContextAccessor httpContextAccessor)" sınıf adının yanında yazılıyor.
// Ayrı bir alan (_httpContextAccessor) ve constructor gövdesi yazmaya gerek kalmıyor;
// httpContextAccessor parametresi sınıfın her yerinden doğrudan kullanılabiliyor. DI yine aynı şekilde verir.

// HTTP isteği yoksa (arka plan işi) şirket, işin açtığı kapsamdan okunur: BackgroundCompanyScope.
public class CurrentUserService(IHttpContextAccessor httpContextAccessor, BackgroundCompanyScope backgroundCompanyScope) : ICurrentUserService
{
    // Giriş yapmış mı?
    public bool IsAuthenticated
    {
        get
        {
            ClaimsPrincipal? user = GetUser();

            // Kullanıcı ya da kimlik bilgisi yoksa giriş yapılmamıştır.
            if (user?.Identity == null)
            {
                return false;
            }

            return user.Identity.IsAuthenticated;
        }
    }

    // Giriş yapanın kullanıcı Id'si. Token'da "NameIdentifier" adıyla duruyor.
    public Guid? UserId
    {
        get
        {
            return GetGuidClaim(ClaimTypes.NameIdentifier);
        }
    }

    // Giriş yapanın şirket Id'si. Token'da bizim verdiğimiz "companyId" adıyla duruyor.
    public Guid? CompanyId
    {
        get
        {
            // Arka plan işi: HTTP isteği yok, token yok. İş hangi şirket için çalışıyorsa o (yoksa null).
            // Gerçek bir istekte bu dal hiç çalışmaz; şirket her zaman token'dan okunur.
            if (httpContextAccessor.HttpContext is null)
            {
                return backgroundCompanyScope.CompanyId;
            }

            return GetGuidClaim(ClaimNames.CompanyId);
        }
    }

    // Giriş yapan bu rolde mi? Giriş yapılmadıysa her zaman false.
    public bool IsInRole(string role)
    {
        ClaimsPrincipal? user = GetUser();

        if (user == null)
        {
            return false;
        }

        return user.IsInRole(role);
    }

    // O anki isteğin kullanıcısını verir.
    // HTTP isteği olmayan yerlerde (örneğin arka plan işlerinde) HttpContext yoktur; o zaman null döner.
    // "?." → HttpContext null ise hata vermeden null döndürür.
    private ClaimsPrincipal? GetUser()
    {
        return httpContextAccessor.HttpContext?.User;
    }

    // Token'daki bir bilgiyi (claim) okuyup Guid'e çevirir.
    // Bilgi yoksa ya da Guid formatında değilse null döner, HATA FIRLATMAZ;
    // böylece eksik ya da bozuk bir token uygulamayı çökertmez, sadece "bilgi yok" sayılır.
    private Guid? GetGuidClaim(string claimType)
    {
        // Token'da bu adla bir bilgi var mı? Varsa değerini (metin olarak) al. Kullanıcı yoksa null.
        string? value = GetUser()?.FindFirstValue(claimType);

        // TryParse: "metni Guid'e çevirmeyi dene. Başarırsan true döner ve sonucu 'id'ye yazar,
        // başaramazsan false döner." Hata fırlatmadan güvenli çeviri.
        if (Guid.TryParse(value, out Guid id))
        {
            return id;
        }

        return null;
    }
}