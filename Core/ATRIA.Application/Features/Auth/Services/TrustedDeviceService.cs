using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Helpers;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Auth.Services;

// Güvenilen cihazların kuralları tek yerde: güven verme, girişte tanıma, kaldırma.
// Anahtar girişten sonra cihaza bir kez verilir; sonraki isteklerde X-Trusted-Device başlığında gelir (IRequestContext).
// Güven sadece KOD adımını atlatır; şifre her zaman sorulur.
// Kararlar: proje notları, "İki adımlı giriş kararları (23 Aralık 2026)".
public class TrustedDeviceService(
    ITrustedDeviceStore deviceStore,
    IRequestContext requestContext)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(30);

    private const string UnknownDevice = "Bilinmeyen cihaz";

    // Geçici şifreyle girişte (ilk giriş, güvenliğe alınıp açılan hesap) güven yok: kod her zaman sorulur
    public static bool CanTrust(AppUser user)
    {
        return user.Status != AccountStatus.PendingFirstLogin;
    }

    // Cihazı ekler ama KAYDETMEZ (çağıranın kaydıyla yazılır); anahtar cevapta bir kez döner
    public IssuedDeviceTrust Trust(AppUser user, DateTime nowUtc)
    {
        (string value, string hash) = SecureToken.Create();
        DateTime expiresAt = nowUtc + Lifetime;

        deviceStore.Add(new TrustedDevice
        {
            UserId = user.Id,
            TokenHash = hash,
            DeviceName = requestContext.Device ?? UnknownDevice,
            LastUsedAt = nowUtc,
            ExpiresAt = expiresAt
        });

        return new IssuedDeviceTrust(value, expiresAt);
    }

    // İsteğin geldiği cihaz bu kişinin güvenilen cihazıysa onu döner; değilse null
    public async Task<TrustedDevice?> FindCurrentAsync(AppUser user, DateTime nowUtc, CancellationToken cancellationToken)
    {
        string? tokenHash = CurrentTokenHash();
        if (tokenHash is null || !CanTrust(user))
        {
            return null;
        }

        return await deviceStore.FindActiveAsync(user.Id, tokenHash, nowUtc, cancellationToken);
    }

    public bool IsCurrent(TrustedDevice device)
    {
        return device.TokenHash == CurrentTokenHash();
    }

    // Kişinin BÜTÜN cihazlarının güvenini siler. KAYDETMEZ (çağıranın kaydıyla yazılır); silinen sayısını döner.
    public Task<int> RevokeAllAsync(Guid userId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        return RevokeAsync(userId, keepCurrent: false, nowUtc, cancellationToken);
    }

    // İşlemin yapıldığı cihaz hariç hepsinin güvenini siler (Profilim'de şifre ve telefon değişikliği). KAYDETMEZ.
    public Task<int> RevokeOthersAsync(Guid userId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        return RevokeAsync(userId, keepCurrent: true, nowUtc, cancellationToken);
    }

    private async Task<int> RevokeAsync(Guid userId, bool keepCurrent, DateTime nowUtc, CancellationToken cancellationToken)
    {
        IReadOnlyList<TrustedDevice> devices = await deviceStore.GetActiveAsync(userId, nowUtc, cancellationToken);
        int count = 0;

        foreach (TrustedDevice device in devices)
        {
            if (keepCurrent && IsCurrent(device))
            {
                continue;
            }

            device.RevokedAt = nowUtc;
            count++;
        }

        return count;
    }

    private string? CurrentTokenHash()
    {
        string? token = requestContext.TrustedDeviceToken;
        return string.IsNullOrWhiteSpace(token) ? null : SecureToken.Hash(token);
    }
}

// Cihaza verilen anahtar: Value sadece cevapta döner, hiçbir yerde saklanmaz
public record IssuedDeviceTrust(string Value, DateTime ExpiresAt);