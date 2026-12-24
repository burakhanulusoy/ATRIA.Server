using System.Text.RegularExpressions;

namespace ATRIA.Application.Features.Ai.Helpers;

// Kişinin yazdığı metindeki T.C. kimlik, kart ve IBAN numaraları yapay zekâya gitmeden önce gizlenir.
// Numaranın kontrol hanesine bakılır: telefon, sipariş numarası gibi başka sayılar gizlenmez.
public static partial class SensitiveNumbers
{
    // Hidden: gizlenen numaralar, gizlenme sırasıyla ("[gizli numara 1]" ilkidir)
    public static (string Text, IReadOnlyList<string> Hidden) Hide(string text)
    {
        var hidden = new List<string>();

        string result = IbanPattern().Replace(text, HideMatch);
        result = CardPattern().Replace(result, match => IsCardNumber(DigitsOf(match.Value)) ? HideMatch(match) : match.Value);
        result = IdentityPattern().Replace(result, match => IsIdentityNumber(DigitsOf(match.Value)) ? HideMatch(match) : match.Value);

        return (result, hidden);

        string HideMatch(Match match)
        {
            hidden.Add(match.Value);
            return $"[gizli numara {hidden.Count}]";
        }
    }

    // TR + 24 rakam, arada boşluk olabilir
    [GeneratedRegex(@"\bTR\s?\d{2}(?:\s?\d){22}(?!\d)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex IbanPattern();

    // 13-19 rakam, arada boşluk ya da tire olabilir
    [GeneratedRegex(@"(?<!\d)\d(?:[ -]?\d){12,18}(?!\d)")]
    private static partial Regex CardPattern();

    [GeneratedRegex(@"(?<!\d)[1-9]\d{10}(?!\d)")]
    private static partial Regex IdentityPattern();

    private static int[] DigitsOf(string text)
    {
        return text.Where(char.IsAsciiDigit).Select(c => c - '0').ToArray();
    }

    // Luhn: sondan başlayarak her ikinci rakam iki katı alınır, toplam 10'a bölünür
    private static bool IsCardNumber(int[] digits)
    {
        int sum = 0;
        for (int i = 0; i < digits.Length; i++)
        {
            int digit = digits[digits.Length - 1 - i];
            int value = i % 2 == 1 ? digit * 2 : digit;
            sum += value > 9 ? value - 9 : value;
        }

        return sum % 10 == 0;
    }

    // Son iki hane ilk dokuz haneden hesaplanır
    private static bool IsIdentityNumber(int[] digits)
    {
        int odd = digits[0] + digits[2] + digits[4] + digits[6] + digits[8];
        int even = digits[1] + digits[3] + digits[5] + digits[7];
        int tenth = (odd * 7 - even + 100) % 10;

        return digits[9] == tenth && digits[10] == digits.Take(10).Sum() % 10;
    }
}