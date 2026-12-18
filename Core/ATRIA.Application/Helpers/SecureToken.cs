using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace ATRIA.Application.Helpers;

// Tek kullanımlık bilet üretimi: 32 bayt rastgele değer (adres satırında da sorunsuz Base64Url) ve SHA-256 özeti.
// Değer kullanıcıya BİR KEZ döner, veritabanına sadece özeti yazılır.
public static class SecureToken
{
    private const int ByteLength = 32;

    public static (string Value, string Hash) Create()
    {
        string value = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(ByteLength));
        return (value, Hash(value));
    }

    // Gelen bilet hash'lenip tablodaki özetle aranır (hex, küçük harf, 64 karakter)
    public static string Hash(string value)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(value.Trim()));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}