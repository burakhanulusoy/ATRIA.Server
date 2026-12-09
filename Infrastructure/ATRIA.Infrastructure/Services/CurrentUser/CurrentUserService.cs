using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace ATRIA.Infrastructure.Services.CurrentUser;

// İstekteki token'dan kullanıcı bilgilerini okur.
// IHttpContextAccessor: o anki HTTP isteğine (HttpContext) her yerden erişmeyi sağlar.
// Token'ı JWT middleware'i zaten doğrulayıp HttpContext.User'a koymuş oluyor; biz sadece okuyoruz.
public class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    // Kısayol: o anki isteğin kullanıcısı. İstek yoksa (örn. arka plan işi) null.
    private ClaimsPrincipal? User => httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated ?? false;

    public Guid? UserId => GetGuidClaim(ClaimTypes.NameIdentifier);

    public Guid? CompanyId => GetGuidClaim(ClaimNames.CompanyId);

    public bool IsInRole(string role) => User?.IsInRole(role) ?? false;

    // Token'daki bir bilgiyi Guid'e çevirir. Bilgi yoksa ya da Guid değilse null döner, hata fırlatmaz.
    // TryParse: "çevirebilirsen çevir, çeviremezsen false de" demek; bozuk bir token uygulamayı çökertmez.
    private Guid? GetGuidClaim(string claimType)
        => Guid.TryParse(User?.FindFirstValue(claimType), out var id) ? id : null;
}