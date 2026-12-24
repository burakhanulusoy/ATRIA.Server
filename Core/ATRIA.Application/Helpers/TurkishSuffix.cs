using System.Globalization;

namespace ATRIA.Application.Helpers;

// Kişi adlarına gelen ekler. Türkçede ek, son ünlüye göre değişir (ünlü uyumu).
public static class TurkishSuffix
{
    private const string Vowels = "aeıioöuüAEIİOÖUÜ";

    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    // "Zeynep Arslan'ın", "Gül Kara'nın", "Ayşe Koç'un"
    public static string Genitive(string name)
    {
        // Son ünlüye göre: a/ı -> ın, e/i -> in, o/u -> un, ö/ü -> ün
        string suffix = "in";
        switch (LastVowel(name))
        {
            case 'a':
            case 'ı':
                suffix = "ın";
                break;
            case 'o':
            case 'u':
                suffix = "un";
                break;
            case 'ö':
            case 'ü':
                suffix = "ün";
                break;
        }

        // Ünlüyle bitiyorsa araya "n" girer: Kara'nın
        return EndsWithVowel(name) ? $"{name}'n{suffix}" : $"{name}'{suffix}";
    }

    // "Zeynep Arslan'la", "Gül Kara'yla", "Ali Şen'le"
    public static string With(string name)
    {
        string suffix = LastVowel(name) is 'a' or 'ı' or 'o' or 'u' ? "la" : "le";
        return EndsWithVowel(name) ? $"{name}'y{suffix}" : $"{name}'{suffix}";
    }

    private static char LastVowel(string name)
    {
        return char.ToLower(name.LastOrDefault(letter => Vowels.Contains(letter), 'i'), Turkish);
    }

    private static bool EndsWithVowel(string name)
    {
        return name.Length > 0 && Vowels.Contains(name[^1]);
    }
}