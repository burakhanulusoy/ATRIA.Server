using System.Globalization;
using System.Text;

namespace ATRIA.Application.Features.People.Helpers;

// Kullanıcı adı üretme kuralları:
// - Küçük harf, Türkçe karakterler sadeleşir: "Çağrı Öztürk" -> "cagri.ozturk"
// - Birden fazla ad/soyad noktayla birleşir: "Ayşe Nur Kaya" -> "ayse.nur.kaya"
// - Harf ve rakam dışındaki karakterler atılır: "D'Angelo" -> "dangelo"
// Aynı ad varsa sayı eklemek handler'ın işi (WithNumber).
public static class LoginNameGenerator
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");
    private const int MaxBaseLength = 90;   // LoginName sütunu 100; sona eklenecek sayıya yer kalsın

    public static string CreateBase(string firstName, string lastName)
    {
        // Türkçe kültürle küçült: "İ" -> "i", "I" -> "ı" (Türkçe olmayan kültürde "I" -> "i" olur ve "IŞIK" yanlış çıkar)
        string lowered = $"{firstName} {lastName}".ToLower(Turkish);

        var builder = new StringBuilder();
        foreach (char character in lowered)
        {
            char mapped = MapTurkishCharacter(character);

            if (char.IsAsciiLetterLower(mapped) || char.IsAsciiDigit(mapped))
            {
                builder.Append(mapped);
            }
            else if (char.IsWhiteSpace(mapped) || mapped == '-')
            {
                // Boşluk ve tire, ad parçalarını ayırır: "Ali-Rıza" -> "ali.riza"
                builder.Append('.');
            }
            else
            {
                // Türkçe dışı aksanlı harfleri sadeleştir: "é" -> "e". Kalan her şey (apostrof vb.) atılır.
                string withoutAccent = RemoveAccent(mapped);
                if (withoutAccent.Length == 1 && char.IsAsciiLetterLower(withoutAccent[0]))
                {
                    builder.Append(withoutAccent[0]);
                }
            }
        }

        // Ardışık, baştaki ve sondaki noktaları temizle: ".ayse..kaya." -> "ayse.kaya"
        string[] parts = builder.ToString().Split('.', StringSplitOptions.RemoveEmptyEntries);
        string result = string.Join('.', parts);

        if (result.Length == 0)
        {
            result = "kullanici";   // Adın tamamı atılabilir karakterlerden oluşuyorsa (pratikte olmaz)
        }

        if (result.Length > MaxBaseLength)
        {
            result = result[..MaxBaseLength].TrimEnd('.');
        }

        return result;
    }

    // 1. aday sayısız ("ahmet.yilmaz"), sonrakiler sayılı ("ahmet.yilmaz2", "ahmet.yilmaz3")
    public static string WithNumber(string baseName, int number)
    {
        if (number <= 1)
        {
            return baseName;
        }

        return $"{baseName}{number}";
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

    // FormD: "é" harfini "e" + "´" (aksan işareti) olarak ikiye ayırır; aksan işaretini atınca "e" kalır
    private static string RemoveAccent(char character)
    {
        string decomposed = character.ToString().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder();

        foreach (char part in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(part) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(part);
            }
        }

        return builder.ToString();
    }
}