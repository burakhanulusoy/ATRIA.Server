namespace ATRIA.Application.Features.Meetings.Helpers;

// Başlık boş bırakılırsa: "Zeynep Arslan'ın toplantısı", "Gül Kara'nın toplantısı", "Ayşe Koç'un toplantısı".
// Türkçede iyelik eki son ünlüye göre değişir (ünlü uyumu); sözcük ünlüyle bitiyorsa araya "n" girer.
public static class MeetingTitles
{
    private const string Vowels = "aeıioöuüAEIİOÖUÜ";

    public static string Default(string firstName, string lastName)
    {
        return $"{firstName} {lastName}{GenitiveSuffix(lastName)} toplantısı";
    }

    private static string GenitiveSuffix(string word)
    {
        char? lastVowel = null;
        foreach (char letter in word)
        {
            if (Vowels.Contains(letter))
            {
                lastVowel = letter;
            }
        }

        // Son ünlüye göre ek: a/ı -> ın, e/i -> in, o/u -> un, ö/ü -> ün
        string suffix = "in";
        if (lastVowel is not null)
        {
            switch (char.ToLower(lastVowel.Value, new System.Globalization.CultureInfo("tr-TR")))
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
        }

        // Ünlüyle bitiyorsa kaynaştırma "n": Kara'nın
        bool endsWithVowel = word.Length > 0 && Vowels.Contains(word[^1]);
        return endsWithVowel ? $"'n{suffix}" : $"'{suffix}";
    }
}