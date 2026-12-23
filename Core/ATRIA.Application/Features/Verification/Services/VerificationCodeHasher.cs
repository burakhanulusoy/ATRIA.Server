using ATRIA.Application.Options;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text;

namespace ATRIA.Application.Features.Verification.Services;

// Kodun ve hedefin (numara ya da adres) HMAC-SHA256 özeti. Anahtar Secrets.json'da (VerificationCodes:HmacKey).
// Neden düz SHA-256 değil? 6 haneli kodun bütün olasılıkları (1 milyon) saniyede denenebilir; anahtarsız özet bir işe yaramaz.
// Kod özeti kaydın Id'sini ve amacı da içerir: aynı kod başka bir kayıtta ya da başka amaçta eşleşmez.
// Singleton: anahtar bir kez okunur.
public class VerificationCodeHasher(IOptions<VerificationCodeOptions> options)
{
    private readonly byte[] key = Convert.FromBase64String(options.Value.HmacKey);

    public string HashCode(Guid codeId, VerificationPurpose purpose, string code)
    {
        return Hash($"code|{codeId:N}|{purpose}|{code.Trim()}");
    }

    // Yedek kod kişiye bağlıdır: aynı kod başka bir hesapta geçmez
    public string HashBackupCode(Guid userId, string code)
    {
        return Hash($"backup|{userId:N}|{code}");
    }

    // Numara ya da adres: boşluklar atılır, küçük harfe çevrilir (Ahmet@ABC.com ile ahmet@abc.com aynı hedef)
    public string HashDestination(string destination)
    {
        return Hash($"destination|{destination.Trim().ToLowerInvariant()}");
    }

    // Sabit zamanlı karşılaştırma: kaçıncı karakterde farklı olduğu süreden anlaşılmasın
    public static bool AreEqual(string expectedHash, string actualHash)
    {
        return CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(expectedHash),
            Encoding.ASCII.GetBytes(actualHash));
    }

    private string Hash(string value)
    {
        byte[] hash = HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}