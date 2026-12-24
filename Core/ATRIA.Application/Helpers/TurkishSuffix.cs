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
        char lastVowel = name.LastOrDefault(letter => Vowels.Contains(letter), 'i');

        // Son ünlüye göre: a/ı -> ın, e/i -> in, o/u -> un, ö/ü -> ün
        string suffix = "in";
        switch (char.ToLower(lastVowel, Turkish))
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
        bool endsWithVowel = name.Length > 0 && Vowels.Contains(name[^1]);
        return endsWithVowel ? $"{name}'n{suffix}" : $"{name}'{suffix}";
    }
}