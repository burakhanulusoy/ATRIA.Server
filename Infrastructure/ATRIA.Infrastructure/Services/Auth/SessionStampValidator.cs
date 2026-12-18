using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Helpers;
using Microsoft.Extensions.Caching.Memory;

namespace ATRIA.Infrastructure.Services.Auth;

// Token'daki damga özetini kişinin güncel damgasıyla karşılaştırır. Güncel özet kişi başına 1 dakika bellekte durur.
// Önbellekteki özet tutmazsa veritabanına BİR KEZ daha bakılır: önbellek eskiyse (ör. yeni şifreyle yeni token alındı)
// yeni token haksız yere reddedilmez; gerçekten eski token ise yine reddedilir.
// Kararlar: proje notları, "Profilim P5 kararları (18 Aralık 2026)".
public class SessionStampValidator(IMemoryCache cache, IUserReadService userReadService) : ISessionStampValidator
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(1);

    public async Task<bool> IsCurrentAsync(Guid userId, string? stampFingerprint, CancellationToken cancellationToken = default)
    {
        // Damgasız token (bu değişiklikten önce alınmış) kabul edilmez
        if (string.IsNullOrEmpty(stampFingerprint))
        {
            return false;
        }

        if (cache.TryGetValue(CacheKey(userId), out string? cached) && cached == stampFingerprint)
        {
            return true;
        }

        string? securityStamp = await userReadService.GetSecurityStampAsync(userId, cancellationToken);
        if (securityStamp is null)
        {
            return false;   // Kişi yok
        }

        string current = SecurityStampFingerprint.Create(securityStamp);
        cache.Set(CacheKey(userId), current, CacheDuration);

        return current == stampFingerprint;
    }

    public void Forget(Guid userId)
    {
        cache.Remove(CacheKey(userId));
    }

    private static string CacheKey(Guid userId)
    {
        return $"session-stamp:{userId:N}";
    }
}