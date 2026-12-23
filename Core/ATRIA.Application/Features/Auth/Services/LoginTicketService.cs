using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Helpers;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Auth.Services;

// Giriş bileti: şifre doğru girildikten sonra verilir, kod adımında geri gelir. 10 dakika, tek kullanımlık;
// tabloda sadece özeti durur. Bilet oturum açmaz: yanında doğru kod da gerekir.
// Bilet verildiği andaki güvenlik damgasını taşır. Arada şifre değişirse, hesap kapanır ya da güvenliğe alınırsa damga
// yenilenir ve bilet kendiliğinden geçersiz kalır (eski şifreyle alınmış bilet kullanılamaz).
// Aynı kişinin birden çok açık bileti olabilir (iki cihazda aynı anda giriş); yenisi eskisini iptal etmez.
// Kararlar: proje notları, "İki adımlı giriş kararları (23 Aralık 2026)".
public class LoginTicketService(
    ISecurityTokenStore tokenStore,
    UserManager<AppUser> userManager)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    // Bileti ekler ama KAYDETMEZ (çağıranın kaydıyla yazılır); değeri kullanıcıya bir kez döner
    public IssuedLoginTicket Issue(AppUser user, bool rememberMe)
    {
        (string value, string hash) = SecureToken.Create();
        DateTime expiresAt = DateTime.UtcNow + Lifetime;

        tokenStore.Add(new SecurityToken
        {
            UserId = user.Id,
            Purpose = SecurityTokenPurpose.LoginChallenge,
            TokenHash = hash,
            ExpiresAt = expiresAt,
            IsRememberMe = rememberMe,
            StampFingerprint = SecurityStampFingerprint.Create(user.SecurityStamp)
        });

        return new IssuedLoginTicket(value, expiresAt);
    }

    // Geçerli bilet ve sahibi; bilet kullanılmış, süresi dolmuş ya da hesabın durumu değişmişse null
    public async Task<OpenLoginTicket?> FindAsync(string ticketValue, CancellationToken cancellationToken)
    {
        SecurityToken? token = await tokenStore.GetValidAsync(
            SecureToken.Hash(ticketValue), SecurityTokenPurpose.LoginChallenge, DateTime.UtcNow, cancellationToken);
        if (token is null)
        {
            return null;
        }

        AppUser? user = await userManager.FindByIdAsync(token.UserId.ToString());
        if (user is null
            || user.Status is AccountStatus.Closed or AccountStatus.Draft
            || user.SecuredAt is not null
            || token.StampFingerprint != SecurityStampFingerprint.Create(user.SecurityStamp))
        {
            return null;
        }

        return new OpenLoginTicket(token, user);
    }
}

// Verilen bilet: Value sadece cevapta döner, hiçbir yerde saklanmaz
public record IssuedLoginTicket(string Value, DateTime ExpiresAt);

// Geçerli bilet (takip edilen nesne) ve sahibi
public record OpenLoginTicket(SecurityToken Token, AppUser User);