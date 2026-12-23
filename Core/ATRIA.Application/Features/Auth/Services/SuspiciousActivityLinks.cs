using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Helpers;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Auth.Services;

// "Bu işlemi ben yapmadım" bağlantısının bileti: güvenlik e-postası gönderilirken verilir (P8b), sayfada okunur (P8a).
// 7 gün, tek kullanımlık, SHA-256 özetiyle saklanır (SecurityTokens). Her e-postanın kendi bileti var; biri diğerini iptal etmez.
// Hesap güvenliğe alınınca kişinin açık biletlerinin hepsi iptal edilir.
// Kararlar: proje notları, "Profilim P8 kararları (18 Aralık 2026)".
public class SuspiciousActivityLinks(
    ISecurityTokenStore tokenStore,
    UserManager<AppUser> userManager,
    IRequestContext requestContext)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    // Bileti ekler ama KAYDETMEZ (çağıranın kaydıyla yazılır); değeri döner (sadece e-postanın bağlantısına girer).
    // title: e-postanın konusu ("Şifreniz değiştirildi"); occurredAtUtc: işlemin anı. IP ve cihaz bu isteğinki.
    public IssuedLink Issue(AppUser user, string title, DateTime occurredAtUtc)
    {
        (string value, string hash) = SecureToken.Create();
        DateTime expiresAt = DateTime.UtcNow + Lifetime;

        tokenStore.Add(new SecurityToken
        {
            UserId = user.Id,
            Purpose = SecurityTokenPurpose.SuspiciousActivityReport,
            TokenHash = hash,
            ExpiresAt = expiresAt,
            ContextTitle = title,
            ContextOccurredAt = occurredAtUtc,
            ContextIpAddress = requestContext.IpAddress,
            ContextDevice = requestContext.Device
        });

        return new IssuedLink(value, expiresAt);
    }

    // Güvenlik e-postaları için (P8b): hesap bağlantıyı kullanabilecek durumdaysa bilet verir, değilse null
    // (kapatılmış, taslak ya da zaten güvenliğe alınmış hesap: e-posta düğmesiz, eskisi gibi gider).
    public IssuedLink? TryIssue(AppUser user, string title, DateTime occurredAtUtc)
    {
        // Uygulama sahibinin İK'sı yok: hesabını güvenliğe alsa açacak kimse olmaz, bu yüzden düğme verilmez
        if (user.Status is AccountStatus.Closed or AccountStatus.Draft || user.SecuredAt is not null || user.CompanyId is null)
        {
            return null;
        }

        return Issue(user, title, occurredAtUtc);
    }

    // Geçerli bilet ve sahibi. Bilet kullanılmış, iptal edilmiş, süresi dolmuş ya da hesap kapatılmış,
    // açılmamış veya zaten güvenliğe alınmışsa null (hepsi aynı "bağlantı geçerli değil" mesajı).
    public async Task<OpenLink?> FindAsync(string tokenValue, DateTime nowUtc, CancellationToken cancellationToken)
    {
        SecurityToken? token = await tokenStore.GetValidAsync(
            SecureToken.Hash(tokenValue), SecurityTokenPurpose.SuspiciousActivityReport, nowUtc, cancellationToken);
        if (token is null)
        {
            return null;
        }

        AppUser? user = await userManager.FindByIdAsync(token.UserId.ToString());
        if (user is null
            || user.Status is AccountStatus.Closed or AccountStatus.Draft
            || user.SecuredAt is not null
            || user.CompanyId is null)
        {
            return null;
        }

        return new OpenLink(token, user);
    }

    // Hesap güvenliğe alındıktan sonra: kişinin diğer bağlantıları da geçersiz (doğrudan SQL)
    public Task RevokeAllAsync(Guid userId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        return tokenStore.RevokeActiveAsync(userId, SecurityTokenPurpose.SuspiciousActivityReport, nowUtc, cancellationToken);
    }
}

// Verilen bağlantı: Value sadece e-postaya yazılır, hiçbir yerde saklanmaz
public record IssuedLink(string Value, DateTime ExpiresAt);

// Geçerli bilet (takip edilen nesne) ve sahibi
public record OpenLink(SecurityToken Token, AppUser User);