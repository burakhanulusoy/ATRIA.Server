using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Helpers;

namespace ATRIA.Infrastructure.Services.Auth;

// Token'daki damga özetini kişinin güncel damgasıyla karşılaştırır. Güncel özet kişi başına 1 dakika ortak bellekte durur:
// şifre 1. API'de değişince eski oturum 2. API'de de hemen düşer. (Redis'e ulaşılamıyorsa diğer API'de en geç 1 dakikada.)
// Önbellekteki özet tutmazsa veritabanına BİR KEZ daha bakılır: önbellek eskiyse (ör. yeni şifreyle yeni token alındı)
// yeni token haksız yere reddedilmez; gerçekten eski token ise yine reddedilir.
// Kararlar: proje notları, "Profilim P5 kararları (18 Aralık 2026)".
public class SessionStampValidator(ISharedStore store, IUserReadService userReadService) : ISessionStampValidator
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(1);

    public async Task<bool> IsCurrentAsync(Guid userId, string? stampFingerprint, CancellationToken cancellationToken = default)
    {
        // Damgasız token (bu değişiklikten önce alınmış) kabul edilmez
        if (string.IsNullOrEmpty(stampFingerprint))
        {
            return false;
        }

        if (await store.GetAsync(KeyFor(userId)) == stampFingerprint)
        {
            return true;
        }

        string? securityStamp = await userReadService.GetSecurityStampAsync(userId, cancellationToken);
        if (securityStamp is null)
        {
            return false;   // Kişi yok
        }

        string current = SecurityStampFingerprint.Create(securityStamp);
        await store.SetAsync(KeyFor(userId), current, CacheDuration);

        return current == stampFingerprint;
    }

    public async Task ForgetAsync(Guid userId)
    {
        await store.RemoveAsync(KeyFor(userId));
    }

    private static string KeyFor(Guid userId)
    {
        return $"session-stamp:{userId:N}";
    }
}