using System.Text.RegularExpressions;

namespace ATRIA.Application.Features.Ai.Helpers;

public enum SensitiveNumberKind
{
    Iban = 1,
    Card = 2,
    Identity = 3   // T.C. kimlik
}

// Kişinin yazdığı metindeki T.C. kimlik, kart ve IBAN numaraları yapay zekâya gitmeden önce "[gizli numara 1]" olur,
// hazırlanan yazıda geri konur. Numaranın kontrol hanesine bakılır: telefon, sipariş numarası gibi başka sayılar gizlenmez.
// Her soru için BİR nesne kurulur: peş peşe soruda aynı numara her metinde aynı işareti alır. Hiçbir yere kaydedilmez.
public partial class SensitiveNumbers
{
    private readonly List<(string Value, SensitiveNumberKind Kind)> hidden = [];

    public string Hide(string text)
    {
        string result = IbanPattern().Replace(text, match => Remember(match.Value, SensitiveNumberKind.Iban));
        result = CardPattern().Replace(result, match =>
            IsCardNumber(DigitsOf(match.Value)) ? Remember(match.Value, SensitiveNumberKind.Card) : match.Value);

        return IdentityPattern().Replace(result, match =>
            IsIdentityNumber(DigitsOf(match.Value)) ? Remember(match.Value, SensitiveNumberKind.Identity) : match.Value);
    }

    // Restored: metinde geçen ve geri konan numaraların türü
    public (string Text, IReadOnlyList<SensitiveNumberKind> Restored) Restore(string text)
    {
        var restored = new List<SensitiveNumberKind>();

        for (int i = 0; i < hidden.Count; i++)
        {
            string mark = MarkOf(i);
            if (text.Contains(mark))
            {
                text = text.Replace(mark, hidden[i].Value);
                restored.Add(hidden[i].Kind);
            }
        }

        return (text, restored);
    }

    private string Remember(string value, SensitiveNumberKind kind)
    {
        int index = hidden.FindIndex(h => h.Value == value);
        if (index < 0)
        {
            hidden.Add((value, kind));
            index = hidden.Count - 1;
        }

        return MarkOf(index);
    }

    // Talimatlarda (AssistantPrompts, MeetingMemoryPrompts) bu yazılışıyla geçer
    private static string MarkOf(int index)
    {
        return $"[gizli numara {index + 1}]";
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