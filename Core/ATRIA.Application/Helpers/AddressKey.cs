using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace ATRIA.Application.Helpers;

// IP adresinin ortak bellekte (ISharedStore) anahtar olarak kullanılan özeti: adres Redis'te açık yazılmaz.
// Özet tek başına tam gizlilik değildir (IPv4 adresleri denenerek bulunabilir); kayıtların ömrü de bu yüzden kısadır (en fazla 1 saat).
public static class AddressKey
{
    private const int Length = 16;

    public static string Create(IPAddress? address)
    {
        if (address is null)
        {
            return "unknown";
        }

        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(address.ToString()));
        return Convert.ToHexString(hash)[..Length].ToLowerInvariant();
    }
}