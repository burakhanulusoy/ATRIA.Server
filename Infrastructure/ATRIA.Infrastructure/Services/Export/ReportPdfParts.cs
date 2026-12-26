using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using System.Globalization;

namespace ATRIA.Infrastructure.Services.Export;

// Rapor PDF'lerinin ORTAK parçaları (Raporum, yöneticinin kişi raporu, şirket raporu): renkler, üst ve alt satır,
// kart, açıklama kutucuğu, bölüm başlığı ve yazı biçimleri. Çiziciler "using static" ile kullanır.
internal static class ReportPdfParts
{
    // Atria renkleri (tutanak PDF'i ve Excel ile aynı)
    public const string Navy = "#3443C9";
    public const string Dark = "#101828";
    public const string Muted = "#667085";
    public const string Divider = "#E4E7EC";
    public const string Stripe = "#F6F7F9";
    public const string Warning = "#B54708";
    public const string Danger = "#B42318";

    public const float LogoMaxWidth = 120;
    public const float LogoHeight = 36;

    public static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");
    public static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    // Her sayfanın üstü: solda logo, sağda şirket adı ve belge adı, altında lacivert çizgi
    public static void ComposeReportHeader(IContainer container, string companyName, byte[]? logo, string title)
    {
        container.Column(column =>
        {
            column.Item().Row(row =>
            {
                if (logo is not null)
                {
                    row.ConstantItem(LogoMaxWidth).Height(LogoHeight).AlignLeft().AlignMiddle().Image(logo).FitArea();
                }

                row.RelativeItem().AlignRight().AlignMiddle().Column(text =>
                {
                    text.Item().AlignRight().Text(companyName).SemiBold().FontSize(11);
                    text.Item().AlignRight().Text(title).FontSize(9).FontColor(Muted);
                });
            });

            column.Item().PaddingTop(8).LineHorizontal(0.75f).LineColor(Navy);
        });
    }

    // Her sayfanın altı: "Bu belge kişiye özeldir", oluşturulma (ya da hazırlayan) ve sayfa numarası
    public static void ComposeReportFooter(IContainer container, DateTime generatedAt, string? preparedBy)
    {
        container.Column(column =>
        {
            column.Item().PaddingBottom(4).LineHorizontal(0.5f).LineColor(Divider);
            column.Item().Row(row =>
            {
                row.RelativeItem().Text(text =>
                {
                    text.DefaultTextStyle(style => style.FontSize(7.5f).FontColor(Muted));
                    text.Span("Bu belge kişiye özeldir. ").SemiBold();
                    text.Span(preparedBy is null
                        ? $"Oluşturulma: {generatedAt:dd.MM.yyyy HH:mm} · Atria"
                        : $"Hazırlayan: {preparedBy}, {generatedAt:dd.MM.yyyy HH:mm} · Atria");
                });

                row.AutoItem().AlignRight().Text(text =>
                {
                    text.DefaultTextStyle(style => style.FontSize(7.5f).FontColor(Muted));
                    text.Span("Sayfa ");
                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                });
            });
        });
    }

    // Üstte renkli şerit, etiket, büyük değer, küçük alt yazı
    public static void ComposeCard(IContainer container, string label, string value, string sub, string accent)
    {
        container.Border(0.75f).BorderColor(Divider).Column(column =>
        {
            column.Item().Height(3).Background(accent);
            column.Item().Padding(8).Column(content =>
            {
                content.Spacing(2);
                content.Item().Text(label).FontSize(8).FontColor(Muted);
                content.Item().Text(value).FontSize(13).Bold();
                content.Item().Text(sub).FontSize(7.5f).FontColor(Muted);
            });
        });
    }

    // Açıklama: renkli kutucuk + yazı
    public static void ComposeLegend(IContainer container, string color, string label)
    {
        container.AlignMiddle().Row(row =>
        {
            row.ConstantItem(8).Height(8).Background(color);
            row.AutoItem().PaddingLeft(4).Text(label).FontSize(7.5f).FontColor(Muted);
        });
    }

    public static void ComposeSectionTitle(IContainer container, string title)
    {
        container.PaddingBottom(4).Text(title).FontSize(12).Bold().FontColor(Navy);
    }

    // 30 sn -> "0 dk", 2700 -> "45 dk", 28800 -> "8 sa", 31500 -> "8 sa 45 dk"
    public static string Duration(long seconds)
    {
        int totalMinutes = (int)Math.Round(seconds / 60.0);
        int hours = totalMinutes / 60;
        int minutes = totalMinutes % 60;

        if (hours == 0)
        {
            return $"{minutes} dk";
        }

        return minutes == 0 ? $"{hours} sa" : $"{hours} sa {minutes} dk";
    }

    // 1.5 -> "1,5", 2 -> "2"
    public static string Days(decimal days)
    {
        return days.ToString("0.#", Turkish);
    }

    public static string PeriodText(DateOnly from, DateOnly to)
    {
        if (from == to)
        {
            return from.ToString("d MMMM yyyy", Turkish);
        }

        return from.Year == to.Year
            ? $"{from.ToString("d MMMM", Turkish)} – {to.ToString("d MMMM yyyy", Turkish)}"
            : $"{from.ToString("d MMMM yyyy", Turkish)} – {to.ToString("d MMMM yyyy", Turkish)}";
    }

    // SVG içindeki sayılar: Türkçe kültürde ondalık virgül SVG'yi bozar
    public static string F(float value)
    {
        return value.ToString("0.##", Invariant);
    }

    public static string Escape(string text)
    {
        return text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
    }
}