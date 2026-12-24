using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Assistant.Models;
using System.Text.RegularExpressions;

namespace ATRIA.Application.Features.Assistant.Helpers;

// Hazırlanan yazının mesajı: üstte kısa bir cümle, altında "Kopyala" düğmesinin kopyaladığı yazı
public static partial class AssistantDrafts
{
    // text: yapay zekânın yazdığı hâl. Gizlenen numaralar burada geri konur.
    public static AssistantContent Create(
        AssistantWritingKind kind, string text, SensitiveNumbers numbers, IReadOnlyList<AssistantAction>? sources = null)
    {
        (string draft, IReadOnlyList<SensitiveNumberKind> restored) = numbers.Restore(text.Trim());

        return new AssistantContent(
            DescribeKind(kind, draft),
            Sources: sources,
            CanRate: true,
            UseInFollowUp: true,
            Draft: draft,
            Note: restored.Count == 0 ? null : $"{NameNumbers(restored)} yapay zekâya gönderilmedi, cevaba Atria yerleştirdi.");
    }

    private static string DescribeKind(AssistantWritingKind kind, string draft)
    {
        switch (kind)
        {
            case AssistantWritingKind.Corrected: return "Düzelttim:";
            case AssistantWritingKind.Rewritten: return "Yeniden yazdım:";
            case AssistantWritingKind.Translated: return "Çevirdim:";
            case AssistantWritingKind.Summarized: return "Özetledim:";
            default: return DescribeDraft(draft);
        }
    }

    // Yapay zekâ bilmediği bilgiyi uydurmaz, "[müşterinin adı]" yazar: kişiye neyi dolduracağı söylenir
    private static string DescribeDraft(string draft)
    {
        List<string> blanks = BlankPattern().Matches(draft).Select(m => m.Groups[1].Value.Trim()).Distinct().ToList();

        return blanks.Count == 0
            ? "Taslağı hazırladım."
            : $"Taslağı hazırladım. Köşeli parantezli yerleri sen doldur: {string.Join(", ", blanks)}.";
    }

    private static string NameNumbers(IReadOnlyList<SensitiveNumberKind> kinds)
    {
        if (kinds.Distinct().Count() > 1)
        {
            return "Numaralar";
        }

        switch (kinds[0])
        {
            case SensitiveNumberKind.Iban: return "IBAN";
            case SensitiveNumberKind.Card: return "Kart numarası";
            default: return "T.C. kimlik numarası";
        }
    }

    [GeneratedRegex(@"\[([^\[\]\r\n]{2,60})\]")]
    private static partial Regex BlankPattern();
}