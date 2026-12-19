using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Entities;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace ATRIA.Application.Features.Companies.Helpers;

// Şirket kodu: adın ilk 3 harfi (Türkçe harfler sadeleşir, büyük harf) + "-" + rastgele 4 rakam. "Nova Muhasebe" -> "NOV-8862".
// Kod girişte şirketi bulmak için kullanılır ve sonradan değişmez. Doluysa yeni rakam denenir.
public static class CompanyCodeGenerator
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");
    private const int PrefixLength = 3;
    private const int MaxAttempts = 20;   // 9000 rakamdan 20 deneme: aynı harflerle binlerce şirket olmadan tükenmez

    // "Çağrı Lojistik" -> "CAG", "İz Yapı" -> "IZY". 3 harf çıkmazsa X ile tamamlanır: "3M" -> "MXX".
    public static string CreatePrefix(string companyName)
    {
        // Türkçe kültürle küçült: "I" -> "ı" -> "i", "İ" -> "i"
        string lowered = companyName.ToLower(Turkish);

        var letters = new StringBuilder();
        foreach (char character in lowered)
        {
            char mapped = MapTurkishCharacter(character);
            if (char.IsAsciiLetterLower(mapped))
            {
                letters.Append(mapped);
                if (letters.Length == PrefixLength)
                {
                    break;
                }
            }
        }

        while (letters.Length < PrefixLength)
        {
            letters.Append('x');
        }

        return letters.ToString().ToUpperInvariant();
    }

    // Veritabanında olmayan bir kod. Hepsi doluysa null (pratikte olmaz).
    public static async Task<string?> FindAvailableAsync(string companyName, IRepository<Company> companyRepository)
    {
        string prefix = CreatePrefix(companyName);

        for (int attempt = 0; attempt < MaxAttempts; attempt++)
        {
            string code = $"{prefix}-{RandomNumberGenerator.GetInt32(1000, 10000)}";
            if (!await companyRepository.AnyAsync(c => c.Code == code))
            {
                return code;
            }
        }

        return null;
    }

    private static char MapTurkishCharacter(char character)
    {
        switch (character)
        {
            case 'ç': return 'c';
            case 'ğ': return 'g';
            case 'ı': return 'i';
            case 'ö': return 'o';
            case 'ş': return 's';
            case 'ü': return 'u';
            default: return character;
        }
    }
}