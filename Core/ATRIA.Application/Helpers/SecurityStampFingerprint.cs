using System.Security.Cryptography;
using System.Text;

namespace ATRIA.Application.Helpers;

// Identity güvenlik damgasının (SecurityStamp) token'a yazılan kısa özeti. Damga şifre değişince, sıfırlanınca ve hesap
// kapanınca yenilenir; token'daki özet artık tutmaz ve o token reddedilir (oturum hemen düşer).
// Damganın kendisi yerine özeti: token herkesin okuyabileceği bir metindir, damga dışarı çıkmasın.
// Kararlar: proje notları, "Profilim P5 kararları (18 Aralık 2026)".
public static class SecurityStampFingerprint
{
    private const int Length = 16;   // 64 bitlik özet: çakışma pratikte imkânsız, token kısa kalır

    public static string Create(string? securityStamp)
    {
        if (string.IsNullOrEmpty(securityStamp))
        {
            return string.Empty;
        }

        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(securityStamp));
        return Convert.ToHexString(hash)[..Length].ToLowerInvariant();
    }
}