using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Reports.Results;
using ATRIA.Domain.Enums;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Globalization;
using System.Text;

namespace ATRIA.Infrastructure.Services.Export;

// Raporum PDF'i: "Kişisel Çalışma Raporu" (QuestPDF). Kararlar: proje notları, "Raporum PDF kararları (16 Aralık 2026)".
// Yerleşim (A4 dikey, kurumsal):
//   Her sayfa: üstte logo + şirket adı + belge adı, altta "Bu belge kişiye özeldir", oluşturulma ve sayfa numarası.
//   1. sayfa: kişi kutusu, kartlar, grafik (üst üste çubuklar + planlanan mesai çizgisi).
//   Sonraki sayfalar: döküm tablosu, toplantılar, görevler.
// Dönem uzunluğuna göre: 31 güne kadar günlük, 6 aya kadar haftalık, daha uzunu aylık (grafik ve tablo aynı).
// Grafik SVG olarak çizilir (QuestPDF Svg; yazı tipi Lato, QuestPDF'in kendi yazı tiplerinden).
public class PersonalReportPdfRenderer : IPersonalReportPdfRenderer
{
    // Atria renkleri (tutanak PDF'i ve Excel ile aynı)
    private const string Navy = "#3443C9";
    private const string Dark = "#101828";
    private const string Muted = "#667085";
    private const string Divider = "#E4E7EC";
    private const string Stripe = "#F6F7F9";
    private const string Warning = "#B54708";
    private const string Danger = "#B42318";

    // Grafik renkleri (tasarımdaki Raporum ekranıyla aynı)
    private const string ActiveColor = "#12B76A";
    private const string MeetingColor = "#3443C9";
    private const string CallColor = "#7A5AF8";
    private const string AwayColor = "#F79009";
    private const string PlannedColor = "#98A2B3";
    private const string OffDayColor = "#EAECF0";

    private const float LogoMaxWidth = 120;
    private const float LogoHeight = 36;
    private const float ChartHeight = 290;
    private const float TableBarWidth = 90;

    private const int DailyMaxDays = 31;      // Bu kadar güne kadar günlük
    private const int WeeklyMaxDays = 183;    // Bu kadar güne kadar haftalık, sonrası aylık

    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    public byte[] Render(PersonalReportDocument document)
    {
        PersonalReportResult report = document.Report;
        List<ReportBucket> buckets = BuildBuckets(report);

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(36);
                page.DefaultTextStyle(style => style.FontFamily(Fonts.Lato).FontSize(9.5f).FontColor(Dark));

                page.Header().Element(header => ComposeHeader(header, document));
                page.Content().PaddingVertical(14).Column(column =>
                {
                    column.Spacing(14);

                    // ---------- 1. SAYFA ----------
                    column.Item().Element(box => ComposePersonBox(box, document));
                    column.Item().Element(cards => ComposeCards(cards, report));
                    column.Item().Element(chart => ComposeChart(chart, report, buckets));

                    // ---------- 2. SAYFA VE SONRASI ----------
                    column.Item().PageBreak();
                    column.Item().Element(table => ComposeTable(table, report, buckets));
                    column.Item().Element(meetings => ComposeMeetings(meetings, report));
                    column.Item().Element(tasks => ComposeTasks(tasks, report.Tasks));
                });
                page.Footer().Element(footer => ComposeFooter(footer, document));
            });
        })
            .WithMetadata(new DocumentMetadata
            {
                Title = $"{document.ReportTitle} · {document.PersonName}",
                Author = document.CompanyName
            })
            .GeneratePdf();
    }

    // =====================================================================
    // ÜST VE ALT
    // =====================================================================

    private static void ComposeHeader(IContainer container, PersonalReportDocument document)
    {
        container.Column(column =>
        {
            column.Item().Row(row =>
            {
                if (document.CompanyLogo is not null)
                {
                    row.ConstantItem(LogoMaxWidth).Height(LogoHeight).AlignLeft().AlignMiddle().Image(document.CompanyLogo).FitArea();
                }

                row.RelativeItem().AlignRight().AlignMiddle().Column(text =>
                {
                    text.Item().AlignRight().Text(document.CompanyName).SemiBold().FontSize(11);
                    text.Item().AlignRight().Text(document.ReportTitle).FontSize(9).FontColor(Muted);
                });
            });

            column.Item().PaddingTop(8).LineHorizontal(0.75f).LineColor(Navy);
        });
    }

    private static void ComposeFooter(IContainer container, PersonalReportDocument document)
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
                    text.Span(document.PreparedBy is null
      ? $"Oluşturulma: {document.GeneratedAt:dd.MM.yyyy HH:mm} · Atria"
      : $"Hazırlayan: {document.PreparedBy}, {document.GeneratedAt:dd.MM.yyyy HH:mm} · Atria");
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

    // =====================================================================
    // 1. SAYFA: KİŞİ, KARTLAR, GRAFİK
    // =====================================================================

    private static void ComposePersonBox(IContainer container, PersonalReportDocument document)
    {
        PersonalReportResult report = document.Report;

        container.Background(Stripe).Padding(12).Row(row =>
        {
            row.RelativeItem().Column(person =>
            {
                person.Item().Text(document.PersonName).FontSize(16).Bold();
                string subtitle = document.DepartmentName is null
                    ? document.PersonTitle
                    : $"{document.PersonTitle} · {document.DepartmentName}";
                person.Item().PaddingTop(2).Text(subtitle).FontColor(Muted);
            });

            row.RelativeItem().AlignRight().Column(info =>
            {
                info.Spacing(2);
                info.Item().AlignRight().Text(text =>
                {
                    text.Span("Dönem: ").FontColor(Muted);
                    text.Span(PeriodText(report.From, report.To)).SemiBold();
                });

                string workHours = $"{report.WorkStartTime:HH\\:mm} – {report.WorkEndTime:HH\\:mm}";
                if (report.LunchStartTime is TimeOnly lunchStart && report.LunchEndTime is TimeOnly lunchEnd)
                {
                    workHours += $" (öğle arası {lunchStart:HH\\:mm} – {lunchEnd:HH\\:mm})";
                }

                info.Item().AlignRight().Text(text =>
                {
                    text.Span("Mesai: ").FontColor(Muted);
                    text.Span(workHours).SemiBold();
                });

                info.Item().AlignRight().Text("Sadece mesai saatleri ve çalışma günleri sayılır.").FontSize(8).FontColor(Muted);
            });
        });
    }

    private static void ComposeCards(IContainer container, PersonalReportResult report)
    {
        ReportTotalsResult totals = report.Totals;

        string previousText = report.Previous.HasData
            ? $"Önceki dönem {Duration(report.Previous.ActiveSeconds)}"
            : "Önceki dönem: kayıt yok";
        string awayText = totals.AverageAwaySeconds is int averageAway
            ? $"Günde ortalama {Duration(averageAway)}"
            : "Günde ortalama -";
        ReportLeaveDaysResult leave = report.LeaveDays;
        // Yöneticinin kişi raporunda türler gizli (null): sadece toplam
        string leaveText = leave.Total == 0
            ? "İzin yok"
            : leave.Annual is decimal annual && leave.Excuse is decimal excuse && leave.Sick is decimal sick
                ? $"Yıllık {Days(annual)} · Mazeret {Days(excuse)} · Hastalık {Days(sick)}"
                : "Onaylı izin günleri";

        container.Row(row =>
        {
            row.Spacing(8);
            ComposeCard(row.RelativeItem(), "Aktif süre", Duration(totals.ActiveSeconds), previousText, ActiveColor);
            ComposeCard(row.RelativeItem(), "Toplantı", $"{report.MeetingCount} toplantı", $"Toplam {Duration(totals.MeetingSeconds)}", MeetingColor);
            ComposeCard(row.RelativeItem(), "Görüşme", $"{report.CallCount} görüşme", $"Toplam {Duration(totals.CallSeconds)}", CallColor);
            ComposeCard(row.RelativeItem(), "Uzakta", Duration(totals.AwaySeconds), awayText, AwayColor);
            ComposeCard(row.RelativeItem(), "İzin", $"{Days(leave.Total)} gün", leaveText, PlannedColor);
        });
    }

    private static void ComposeCard(IContainer container, string label, string value, string sub, string accent)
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

    private static void ComposeChart(IContainer container, PersonalReportResult report, List<ReportBucket> buckets)
    {
        string title = GranularityOf(report) switch
        {
            Granularity.Daily => "Günlere göre süre",
            Granularity.Weekly => "Haftalara göre süre",
            _ => "Aylara göre süre"
        };

        container.Border(0.75f).BorderColor(Divider).Padding(12).Column(column =>
        {
            column.Spacing(8);

            column.Item().Row(row =>
            {
                row.RelativeItem().Column(heading =>
                {
                    heading.Item().Text(title).FontSize(12).Bold().FontColor(Navy);
                    heading.Item().Text($"Mesai saatleri içinde, {report.WorkStartTime:HH\\:mm} – {report.WorkEndTime:HH\\:mm}")
                        .FontSize(8).FontColor(Muted);
                });

                // Açıklama: renkler ve planlanan mesai çizgisi
                row.AutoItem().AlignBottom().Row(legend =>
                {
                    legend.Spacing(10);
                    ComposeLegend(legend.AutoItem(), ActiveColor, "Aktif");
                    ComposeLegend(legend.AutoItem(), MeetingColor, "Toplantıda");
                    ComposeLegend(legend.AutoItem(), CallColor, "Görüşmede");
                    ComposeLegend(legend.AutoItem(), AwayColor, "Uzakta");
                    legend.AutoItem().AlignMiddle().Row(planned =>
                    {
                        planned.ConstantItem(14).AlignMiddle().LineHorizontal(1).LineColor(PlannedColor);
                        planned.AutoItem().PaddingLeft(4).Text("Planlanan mesai").FontSize(7.5f).FontColor(Muted);
                    });
                });
            });

            if (buckets.Count == 0)
            {
                column.Item().Height(60).AlignCenter().AlignMiddle().Text("Bu dönemde gösterilecek iş günü yok.").FontColor(Muted);
                return;
            }

            column.Item().Height(ChartHeight).Svg(size => BuildChartSvg(size.Width, size.Height, buckets));

            if (report.IncludesToday)
            {
                column.Item().Text("Bugünün rakamları raporun alındığı ana kadardır.").FontSize(7.5f).Italic().FontColor(Muted);
            }
        });
    }

    private static void ComposeLegend(IContainer container, string color, string label)
    {
        container.AlignMiddle().Row(row =>
        {
            row.ConstantItem(8).Height(8).Background(color);
            row.AutoItem().PaddingLeft(4).Text(label).FontSize(7.5f).FontColor(Muted);
        });
    }

    // ---------- GRAFİK (SVG) ----------
    // Koordinatlar nokta (pt). Sayılar InvariantCulture ile yazılır (Türkçe kültürde ondalık virgül SVG'yi bozar).
    private static string BuildChartSvg(float width, float height, List<ReportBucket> buckets)
    {
        const float left = 34;
        const float right = 6;
        const float top = 8;
        const float bottom = 30;

        float plotWidth = width - left - right;
        float plotHeight = height - top - bottom;
        float baseline = top + plotHeight;

        // Eksen: en büyük çubuk ya da planlanan süre; adım "yuvarlak" saat (en fazla 5 aralık)
        double maxHours = Math.Max(1, buckets.Max(b => Math.Max(b.OnlineSeconds, b.PlannedSeconds)) / 3600.0);
        int step = NiceStep(maxHours);
        int axisMax = (int)Math.Ceiling(maxHours / step) * step;
        float Y(double seconds) => baseline - (float)(seconds / 3600.0 / axisMax * plotHeight);

        var svg = new StringBuilder();
        svg.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{F(width)}\" height=\"{F(height)}\" viewBox=\"0 0 {F(width)} {F(height)}\">");
        svg.Append("<g font-family=\"Lato\" font-size=\"7.5\">");

        // Yatay çizgiler ve saat etiketleri
        for (int hours = 0; hours <= axisMax; hours += step)
        {
            float y = Y(hours * 3600.0);
            svg.Append($"<line x1=\"{F(left)}\" y1=\"{F(y)}\" x2=\"{F(width - right)}\" y2=\"{F(y)}\" stroke=\"{Divider}\" stroke-width=\"0.6\"/>");
            svg.Append($"<text x=\"{F(left - 5)}\" y=\"{F(y + 2.5f)}\" text-anchor=\"end\" fill=\"{Muted}\">{hours} sa</text>");
        }

        float slot = plotWidth / buckets.Count;
        float barWidth = Math.Min(slot * 0.62f, 30);

        for (int i = 0; i < buckets.Count; i++)
        {
            ReportBucket bucket = buckets[i];
            float center = left + slot * i + slot / 2;
            float x = center - barWidth / 2;

            if (bucket.OffLabel is not null)
            {
                // İzinli ya da tatil: çubuk yerine gri alan ve yazı
                float offHeight = Math.Min(plotHeight * 0.35f, 60);
                svg.Append($"<rect x=\"{F(x)}\" y=\"{F(baseline - offHeight)}\" width=\"{F(barWidth)}\" height=\"{F(offHeight)}\" rx=\"2\" fill=\"{OffDayColor}\"/>");
                svg.Append($"<text x=\"{F(center)}\" y=\"{F(baseline - offHeight / 2 + 2.5f)}\" text-anchor=\"middle\" fill=\"{Muted}\" font-size=\"6.5\">{Escape(bucket.OffLabel)}</text>");
            }
            else
            {
                // Alttan yukarı: Aktif, Toplantıda, Görüşmede, Uzakta
                double stacked = 0;
                foreach ((double seconds, string color) in new[]
                         {
                             ((double)bucket.PureActiveSeconds, ActiveColor),
                             ((double)bucket.MeetingSeconds, MeetingColor),
                             ((double)bucket.CallSeconds, CallColor),
                             ((double)bucket.AwaySeconds, AwayColor)
                         })
                {
                    if (seconds <= 0)
                    {
                        continue;
                    }

                    float yTop = Y(stacked + seconds);
                    float yBottom = Y(stacked);
                    svg.Append($"<rect x=\"{F(x)}\" y=\"{F(yTop)}\" width=\"{F(barWidth)}\" height=\"{F(yBottom - yTop)}\" fill=\"{color}\"/>");
                    stacked += seconds;
                }

                // Planlanan mesai: çubuğun üzerinde kesikli çizgi
                if (bucket.PlannedSeconds > 0)
                {
                    float yPlanned = Y(bucket.PlannedSeconds);
                    svg.Append($"<line x1=\"{F(x - 3)}\" y1=\"{F(yPlanned)}\" x2=\"{F(x + barWidth + 3)}\" y2=\"{F(yPlanned)}\" stroke=\"{PlannedColor}\" stroke-width=\"1\" stroke-dasharray=\"3 2\"/>");
                }
            }

            // Alt etiketler: gün ya da dönem adı, bugünse "Bugün"
            string labelColor = bucket.IsToday ? Navy : Muted;
            string weight = bucket.IsToday ? " font-weight=\"bold\"" : string.Empty;
            svg.Append($"<text x=\"{F(center)}\" y=\"{F(baseline + 11)}\" text-anchor=\"middle\" fill=\"{labelColor}\"{weight}>{Escape(bucket.Label)}</text>");
            if (bucket.IsToday)
            {
                svg.Append($"<text x=\"{F(center)}\" y=\"{F(baseline + 21)}\" text-anchor=\"middle\" fill=\"{Navy}\" font-weight=\"bold\">Bugün</text>");
            }
        }

        // Taban çizgisi
        svg.Append($"<line x1=\"{F(left)}\" y1=\"{F(baseline)}\" x2=\"{F(width - right)}\" y2=\"{F(baseline)}\" stroke=\"{PlannedColor}\" stroke-width=\"0.8\"/>");
        svg.Append("</g></svg>");
        return svg.ToString();
    }

    // Saat ekseninin adımı: en fazla 5 aralık olacak "yuvarlak" sayı
    private static int NiceStep(double maxHours)
    {
        int[] steps = [1, 2, 3, 4, 5, 10, 20, 25, 50, 100, 200, 250, 500];
        foreach (int step in steps)
        {
            if (maxHours / step <= 5)
            {
                return step;
            }
        }

        return 1000;
    }

    // =====================================================================
    // 2. SAYFA VE SONRASI: TABLO, TOPLANTILAR, GÖREVLER
    // =====================================================================

    private static void ComposeTable(IContainer container, PersonalReportResult report, List<ReportBucket> buckets)
    {
        Granularity granularity = GranularityOf(report);
        string title = granularity switch
        {
            Granularity.Daily => "Günlük döküm",
            Granularity.Weekly => "Haftalık döküm",
            _ => "Aylık döküm"
        };

        // Çubuk sütunu bütün satırlarda aynı ölçekte
        int maxSeconds = Math.Max(1, report.Days.Max(d => Math.Max(d.OnlineSeconds, d.PlannedWorkSeconds)));
        if (granularity != Granularity.Daily && buckets.Count > 0)
        {
            maxSeconds = Math.Max(1, buckets.Max(b => Math.Max(b.OnlineSeconds, b.PlannedSeconds)));
        }

        container.Column(column =>
        {
            column.Item().Element(heading => ComposeSectionTitle(heading, title));

            // Başlık satırı
            column.Item().BorderBottom(0.75f).BorderColor(Divider).PaddingBottom(4).Row(row =>
            {
                row.RelativeItem(3).Text(granularity == Granularity.Daily ? "Gün" : "Dönem").FontSize(8).FontColor(Muted);
                row.ConstantItem(48).AlignRight().Text("Planlanan").FontSize(8).FontColor(Muted);
                row.ConstantItem(48).AlignRight().Text("Çevrimiçi").FontSize(8).FontColor(Muted);
                row.ConstantItem(48).AlignRight().Text("Aktif").FontSize(8).FontColor(Muted);
                row.ConstantItem(44).AlignRight().Text("Uzakta").FontSize(8).FontColor(Muted);
                row.ConstantItem(44).AlignRight().Text("Toplantı").FontSize(8).FontColor(Muted);
                row.ConstantItem(44).AlignRight().Text("Görüşme").FontSize(8).FontColor(Muted);
                row.ConstantItem(TableBarWidth + 10).PaddingLeft(10).Text(granularity == Granularity.Daily ? "İlk – son" : "").FontSize(8).FontColor(Muted);
            });

            if (granularity == Granularity.Daily)
            {
                foreach (TableLine line in BuildDailyLines(report.Days))
                {
                    column.Item().Element(item => ComposeTableLine(item, line, maxSeconds));
                }
            }
            else
            {
                foreach (ReportBucket bucket in buckets)
                {
                    column.Item().Element(item => ComposeTableLine(item, TableLine.FromBucket(bucket), maxSeconds));
                }
            }

            // Dönem toplamı
            ReportTotalsResult totals = report.Totals;
            column.Item().BorderTop(0.75f).BorderColor(Dark).PaddingVertical(4).Row(row =>
            {
                row.RelativeItem(3).Text($"Toplam ({Days(totals.ExpectedWorkDays)} iş günü)").SemiBold();
                row.ConstantItem(48).AlignRight().Text(Duration(totals.PlannedWorkSeconds)).SemiBold();
                row.ConstantItem(48).AlignRight().Text(Duration(totals.OnlineSeconds)).SemiBold();
                row.ConstantItem(48).AlignRight().Text(Duration(totals.ActiveSeconds)).SemiBold();
                row.ConstantItem(44).AlignRight().Text(Duration(totals.AwaySeconds)).SemiBold();
                row.ConstantItem(44).AlignRight().Text(Duration(totals.MeetingSeconds)).SemiBold();
                row.ConstantItem(44).AlignRight().Text(Duration(totals.CallSeconds)).SemiBold();
                row.ConstantItem(TableBarWidth + 10);
            });
        });
    }

    private static void ComposeTableLine(IContainer container, TableLine line, int maxSeconds)
    {
        // Sayılmayan gün (hafta sonu, tatil, izinli, kayıt yok): tek gri satır
        if (line.GrayText is not null)
        {
            container.Background(Stripe).BorderBottom(0.5f).BorderColor(Divider).PaddingVertical(3).PaddingHorizontal(2)
                .Text(line.GrayText).FontSize(8).FontColor(Muted);
            return;
        }

        container.BorderBottom(0.5f).BorderColor(Divider).PaddingVertical(3).Row(row =>
        {
            row.RelativeItem(3).Text(text =>
            {
                text.Span(line.Label).SemiBold();
                if (line.Note is not null)
                {
                    text.Span($" · {line.Note}").FontSize(8).FontColor(line.IsToday ? Navy : Muted);
                }
            });
            row.ConstantItem(48).AlignRight().Text(Duration(line.PlannedSeconds)).FontColor(Muted);
            row.ConstantItem(48).AlignRight().Text(Duration(line.OnlineSeconds));
            row.ConstantItem(48).AlignRight().Text(Duration(line.ActiveSeconds));
            row.ConstantItem(44).AlignRight().Text(Duration(line.AwaySeconds));
            row.ConstantItem(44).AlignRight().Text(Duration(line.MeetingSeconds));
            row.ConstantItem(44).AlignRight().Text(Duration(line.CallSeconds));

            row.ConstantItem(TableBarWidth + 10).PaddingLeft(10).AlignMiddle().Column(cell =>
            {
                if (line.TimeRange is not null)
                {
                    cell.Item().Text(line.TimeRange).FontSize(7).FontColor(Muted);
                }

                cell.Item().Height(5).Element(bar => ComposeMiniBar(bar, line, maxSeconds));
            });
        });
    }

    // Satırdaki küçük çubuk: aktif, toplantı, görüşme, uzakta (genişlik süreyle orantılı, bütün satırlarda aynı ölçek)
    private static void ComposeMiniBar(IContainer container, TableLine line, int maxSeconds)
    {
        container.Row(row =>
        {
            foreach ((int seconds, string color) in new[]
                     {
                         (line.ActiveSeconds - line.MeetingSeconds - line.CallSeconds, ActiveColor),
                         (line.MeetingSeconds, MeetingColor),
                         (line.CallSeconds, CallColor),
                         (line.AwaySeconds, AwayColor)
                     })
            {
                float width = TableBarWidth * seconds / maxSeconds;
                if (width >= 0.5f)
                {
                    row.ConstantItem(width).Background(color);
                }
            }

            row.RelativeItem();
        });
    }

    private static void ComposeMeetings(IContainer container, PersonalReportResult report)
    {
        container.Column(column =>
        {
            column.Item().Element(heading => ComposeSectionTitle(heading, $"Toplantılar ({report.Meetings.Count})"));

            if (report.Meetings.Count == 0)
            {
                column.Item().Text("Bu dönemde katıldığın toplantı yok.").FontColor(Muted);
                return;
            }

            foreach (ReportMeetingResult meeting in report.Meetings)
            {
                DateTime joinedAt = AppTimeZone.ToTurkeyTime(meeting.JoinedAt);
                column.Item().BorderBottom(0.5f).BorderColor(Divider).PaddingVertical(3).Row(row =>
                {
                    row.ConstantItem(110).Text(joinedAt.ToString("dd MMM yyyy ddd HH:mm", Turkish)).FontColor(Muted);
                    row.RelativeItem().Text(meeting.Title).SemiBold();
                    row.ConstantItem(60).AlignRight().Text(Duration(meeting.Seconds));
                });
            }
        });
    }

    private static void ComposeTasks(IContainer container, ReportTasksResult tasks)
    {
        container.Column(column =>
        {
            column.Spacing(4);
            column.Item().Element(heading => ComposeSectionTitle(heading, "Görevler"));

            column.Item().Text(text =>
            {
                text.Span("Bitiş tarihi bu dönemde olan ");
                text.Span($"{tasks.DueTotal} görevden {tasks.DueCompleted}").SemiBold();
                text.Span(" tamamlandı.");
            });

            column.Item().Text(text =>
            {
                text.DefaultTextStyle(style => style.FontSize(8.5f).FontColor(Muted));
                text.Span($"Dönemde tamamlanan {tasks.CompletedInPeriod} görev: {tasks.CompletedOnTime} zamanında, {tasks.CompletedLate} geç. ");
                text.Span($"Şu an açık {tasks.OpenNow}, geciken {tasks.OverdueNow}.");
            });

            if (tasks.DueRemaining.Count == 0)
            {
                return;
            }

            column.Item().PaddingTop(4).Text("Kalan görevler").SemiBold();
            foreach (ReportTaskItemResult task in tasks.DueRemaining)
            {
                column.Item().BorderBottom(0.5f).BorderColor(Divider).PaddingVertical(3).Row(row =>
                {
                    row.RelativeItem().Text(task.Title);
                    row.ConstantItem(80).AlignRight().Text($"{task.DueDate.ToString("dd MMM yyyy", Turkish)}").FontColor(Muted);

                    (string status, string color) = task.IsOverdue
                        ? ("Gecikti", Danger)
                        : task.Status == WorkTaskStatus.AwaitingApproval ? ("Onay bekliyor", Warning) : ("Yapılacak", Muted);
                    row.ConstantItem(70).AlignRight().Text(status).FontColor(color).SemiBold();
                });
            }
        });
    }

    private static void ComposeSectionTitle(IContainer container, string title)
    {
        container.PaddingBottom(4).Text(title).FontSize(12).Bold().FontColor(Navy);
    }

    // =====================================================================
    // GRAFİK VE TABLO İÇİN GRUPLAMA
    // =====================================================================

    private enum Granularity
    {
        Daily,
        Weekly,
        Monthly
    }

    private static Granularity GranularityOf(PersonalReportResult report)
    {
        int days = report.To.DayNumber - report.From.DayNumber + 1;
        return days <= DailyMaxDays ? Granularity.Daily
            : days <= WeeklyMaxDays ? Granularity.Weekly
            : Granularity.Monthly;
    }

    // Grafikteki çubuklar. Günlükte: iş günleri çubuk, izinli ve tatil günleri gri alan; hafta sonu ve kayıt yok günleri
    // grafikte yer kaplamaz. Haftalık ve aylıkta: o haftanın / ayın sayılan günlerinin toplamı.
    private static List<ReportBucket> BuildBuckets(PersonalReportResult report)
    {
        Granularity granularity = GranularityOf(report);

        if (granularity == Granularity.Daily)
        {
            var buckets = new List<ReportBucket>();
            foreach (ReportDayResult day in report.Days)
            {
                string label = day.Date.ToString("ddd d", Turkish);
                if (IsCounted(day.Kind))
                {
                    buckets.Add(ReportBucket.FromDays(label, day.Date.ToString("dd MMMM ddd", Turkish), [day], day.IsToday));
                }
                else if (day.Kind is ReportDayKind.OnLeave or ReportDayKind.Holiday)
                {
                    buckets.Add(new ReportBucket(label, label, day.IsToday)
                    {
                        OffLabel = day.Kind == ReportDayKind.OnLeave ? "İzinli" : "Tatil"
                    });
                }
            }

            return buckets;
        }

        // Haftalık (Pazartesi başlar) ya da aylık gruplar
        IEnumerable<IGrouping<DateOnly, ReportDayResult>> groups = granularity == Granularity.Weekly
            ? report.Days.GroupBy(d => d.Date.AddDays(-(((int)d.Date.DayOfWeek + 6) % 7)))
            : report.Days.GroupBy(d => new DateOnly(d.Date.Year, d.Date.Month, 1));

        return groups
            .Select(group =>
            {
                List<ReportDayResult> days = group.ToList();
                DateOnly first = days[0].Date;
                DateOnly last = days[^1].Date;

                (string label, string tableLabel) = granularity == Granularity.Weekly
                    ? (first.ToString("d MMM", Turkish), $"{first.ToString("d MMM", Turkish)} – {last.ToString("d MMM yyyy", Turkish)}")
                    : (first.ToString("MMM yy", Turkish), first.ToString("MMMM yyyy", Turkish));

                List<ReportDayResult> counted = days.Where(d => IsCounted(d.Kind)).ToList();
                ReportBucket bucket = ReportBucket.FromDays(label, tableLabel, counted, days.Any(d => d.IsToday));

                // Hiç sayılan günü yoksa: izinli / tatil / kayıt yok
                if (counted.Count == 0)
                {
                    bucket = bucket with
                    {
                        OffLabel = days.Any(d => d.Kind == ReportDayKind.OnLeave) ? "İzinli"
                            : days.Any(d => d.Kind == ReportDayKind.Holiday) ? "Tatil"
                            : null,
                        NoData = days.All(d => d.Kind is ReportDayKind.NoData or ReportDayKind.NotWorkDay)
                    };
                }

                return bucket;
            })
            .Where(b => !b.NoData)
            .ToList();
    }

    // Günlük tablo satırları: sayılan günler tam satır; hafta sonu, tatil, izinli günler tek gri satır;
    // art arda "kayıt yok" günleri (aradaki hafta sonlarıyla) tek satırda birleşir
    private static List<TableLine> BuildDailyLines(List<ReportDayResult> days)
    {
        var lines = new List<TableLine>();
        var noDataRun = new List<ReportDayResult>();

        void FlushNoData()
        {
            List<ReportDayResult> noData = noDataRun.Where(d => d.Kind == ReportDayKind.NoData).ToList();
            if (noData.Count == 0)
            {
                // Sadece hafta sonları birikmiş: her biri kendi gri satırı
                lines.AddRange(noDataRun.Select(GrayLine));
            }
            else
            {
                // Sondaki hafta sonları "kayıt yok" aralığına dahil edilmez
                int lastNoData = noDataRun.FindLastIndex(d => d.Kind == ReportDayKind.NoData);
                DateOnly start = noDataRun[0].Date;
                DateOnly end = noDataRun[lastNoData].Date;
                string range = start == end
                    ? start.ToString("d MMMM ddd", Turkish)
                    : $"{start.ToString("d MMMM", Turkish)} – {end.ToString("d MMMM", Turkish)}";
                lines.Add(new TableLine { GrayText = $"{range} · Kayıt yok" });
                lines.AddRange(noDataRun.Skip(lastNoData + 1).Select(GrayLine));
            }

            noDataRun.Clear();
        }

        foreach (ReportDayResult day in days)
        {
            if (day.Kind == ReportDayKind.NoData || (day.Kind == ReportDayKind.NotWorkDay && noDataRun.Count > 0))
            {
                noDataRun.Add(day);
                continue;
            }

            FlushNoData();
            lines.Add(IsCounted(day.Kind) ? TableLine.FromDay(day) : GrayLine(day));
        }

        FlushNoData();
        return lines;
    }

    private static TableLine GrayLine(ReportDayResult day)
    {
        string kind = day.Kind switch
        {
            ReportDayKind.NotWorkDay => "Hafta sonu",
            ReportDayKind.Holiday => day.HolidayName is null ? "Tatil" : $"Tatil ({day.HolidayName})",
            ReportDayKind.OnLeave => $"İzinli{LeaveSuffix(day.LeaveType)}",
            _ => "Kayıt yok"
        };

        return new TableLine { GrayText = $"{day.Date.ToString("d MMMM ddd", Turkish)} · {kind}" };
    }

    private static string LeaveSuffix(LeaveType? type)
    {
        return type is null ? string.Empty : $" ({DisplayNames.ForLeaveType(type.Value).ToLower(Turkish)})";
    }

    private static bool IsCounted(ReportDayKind kind)
    {
        return kind is ReportDayKind.WorkDay or ReportDayKind.HalfDayHoliday or ReportDayKind.HalfDayLeave;
    }

    // =====================================================================
    // YAZI BİÇİMLERİ
    // =====================================================================

    // 30 sn -> "0 dk", 2700 -> "45 dk", 28800 -> "8 sa", 31500 -> "8 sa 45 dk"
    private static string Duration(int seconds)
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
    private static string Days(decimal days)
    {
        return days.ToString("0.#", Turkish);
    }

    private static string PeriodText(DateOnly from, DateOnly to)
    {
        if (from == to)
        {
            return from.ToString("d MMMM yyyy", Turkish);
        }

        return from.Year == to.Year
            ? $"{from.ToString("d MMMM", Turkish)} – {to.ToString("d MMMM yyyy", Turkish)}"
            : $"{from.ToString("d MMMM yyyy", Turkish)} – {to.ToString("d MMMM yyyy", Turkish)}";
    }

    private static string F(float value)
    {
        return value.ToString("0.##", Invariant);
    }

    private static string Escape(string text)
    {
        return text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
    }

    // =====================================================================
    // İÇ MODELLER
    // =====================================================================

    // Grafikte bir çubuk (gün, hafta ya da ay)
    private sealed record ReportBucket(string Label, string TableLabel, bool IsToday)
    {
        public string? OffLabel { get; init; }        // Doluysa çubuk yerine gri alan: "İzinli", "Tatil"
        public bool NoData { get; init; }             // Grup tamamen kayıt yok: grafiğe ve tabloya girmez

        public int PlannedSeconds { get; init; }
        public int OnlineSeconds { get; init; }
        public int ActiveSeconds { get; init; }
        public int AwaySeconds { get; init; }
        public int MeetingSeconds { get; init; }
        public int CallSeconds { get; init; }
        public decimal WorkDays { get; init; }

        // Grafikte "Aktif" katmanı: toplantı ve görüşme ayrı katman olduğu için aktiften çıkarılır
        public int PureActiveSeconds => Math.Max(0, ActiveSeconds - MeetingSeconds - CallSeconds);

        public static ReportBucket FromDays(string label, string tableLabel, List<ReportDayResult> days, bool isToday)
        {
            return new ReportBucket(label, tableLabel, isToday)
            {
                PlannedSeconds = days.Sum(d => d.PlannedWorkSeconds),
                OnlineSeconds = days.Sum(d => d.OnlineSeconds),
                ActiveSeconds = days.Sum(d => d.ActiveSeconds),
                AwaySeconds = days.Sum(d => d.AwaySeconds),
                MeetingSeconds = days.Sum(d => d.MeetingSeconds),
                CallSeconds = days.Sum(d => d.CallSeconds),
                WorkDays = days.Sum(d => d.Kind is ReportDayKind.HalfDayHoliday or ReportDayKind.HalfDayLeave ? 0.5m : 1m)
            };
        }
    }

    // Tablonun bir satırı. GrayText doluysa tek gri satır (sayılmayan gün).
    private sealed class TableLine
    {
        public string? GrayText { get; init; }

        public string Label { get; init; } = string.Empty;
        public string? Note { get; init; }            // "Bugün (sürüyor)", "Yarım gün izin", "Arife", "3 iş günü"
        public bool IsToday { get; init; }
        public string? TimeRange { get; init; }       // İlk – son çevrimiçi saati (günlükte)

        public int PlannedSeconds { get; init; }
        public int OnlineSeconds { get; init; }
        public int ActiveSeconds { get; init; }
        public int AwaySeconds { get; init; }
        public int MeetingSeconds { get; init; }
        public int CallSeconds { get; init; }

        public static TableLine FromDay(ReportDayResult day)
        {
            string? note = day.IsToday ? "Bugün (sürüyor)"
                : day.Kind == ReportDayKind.HalfDayLeave ? $"Yarım gün izin{LeaveSuffix(day.LeaveType)}"
                : day.Kind == ReportDayKind.HalfDayHoliday ? (day.HolidayName ?? "Arife")
                : null;

            string? timeRange = day.FirstOnlineAt is DateTime first && day.LastOnlineAt is DateTime last
                ? $"{AppTimeZone.ToTurkeyTime(first):HH\\:mm} – {AppTimeZone.ToTurkeyTime(last):HH\\:mm}"
                : null;

            return new TableLine
            {
                Label = day.Date.ToString("d MMMM ddd", Turkish),
                Note = note,
                IsToday = day.IsToday,
                TimeRange = timeRange,
                PlannedSeconds = day.PlannedWorkSeconds,
                OnlineSeconds = day.OnlineSeconds,
                ActiveSeconds = day.ActiveSeconds,
                AwaySeconds = day.AwaySeconds,
                MeetingSeconds = day.MeetingSeconds,
                CallSeconds = day.CallSeconds
            };
        }

        public static TableLine FromBucket(ReportBucket bucket)
        {
            if (bucket.OffLabel is not null)
            {
                return new TableLine { GrayText = $"{bucket.TableLabel} · {bucket.OffLabel}" };
            }

            return new TableLine
            {
                Label = bucket.TableLabel,
                Note = bucket.IsToday ? $"{Days(bucket.WorkDays)} iş günü, sürüyor" : $"{Days(bucket.WorkDays)} iş günü",
                IsToday = bucket.IsToday,
                PlannedSeconds = bucket.PlannedSeconds,
                OnlineSeconds = bucket.OnlineSeconds,
                ActiveSeconds = bucket.ActiveSeconds,
                AwaySeconds = bucket.AwaySeconds,
                MeetingSeconds = bucket.MeetingSeconds,
                CallSeconds = bucket.CallSeconds
            };
        }
    }
}