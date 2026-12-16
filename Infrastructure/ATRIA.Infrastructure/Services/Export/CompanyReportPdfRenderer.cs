using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Reports.Results;
using ATRIA.Domain.Enums;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Text;
using static ATRIA.Infrastructure.Services.Export.ReportPdfParts;

namespace ATRIA.Infrastructure.Services.Export;

// Şirket raporu PDF'i (QuestPDF). Kararlar: proje notları, "Şirket raporu PDF ve Excel kararları (16 Aralık 2026, 4c)".
// Yerleşim (A4 dikey, Raporum PDF'iyle aynı üst ve alt satır):
//   1. sayfa: kapsam kutusu, 4 kart, departman karşılaştırması (üst üste çubuklar ve tablo).
//   2. sayfa: ofis doluluğu ısı haritası (SVG), toplantı kapasitesi (sadece müdür), bekleyen izinler, şu an ofiste.
public class CompanyReportPdfRenderer : ICompanyReportPdfRenderer
{
    // Grafik renkleri (tasarımdaki şirket raporu ekranıyla aynı)
    private const string ActiveColor = "#3443C9";
    private const string MeetingColor = "#8B5CF6";
    private const string CallColor = "#14B8A6";
    private const string AwayColor = "#F59E0B";
    private const string LeaveColor = "#0F766E";
    private const string NeutralColor = "#98A2B3";
    private const string EmptyCellColor = "#F2F4F7";

    // Isı haritası: %60'tan az, 60-70, 70-80, 80-90, %90 ve üstü
    private static readonly string[] HeatColors = ["#DCE1FC", "#B7C0F7", "#8F9CEF", "#5F6FE0", "#3443C9"];

    private static readonly string[] DayShortNames = ["Paz", "Pzt", "Sal", "Çar", "Per", "Cum", "Cmt"];   // DayOfWeek sırası
    private static readonly string[] DayNames = ["Pazar", "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi"];

    private const float BarAreaWidth = 210;
    private const float HeatCellHeight = 22;
    private const float HeatGap = 3;
    private const float HeatHeaderHeight = 14;
    private const float HeatLabelWidth = 30;

    public byte[] Render(CompanyReportDocument document)
    {
        CompanyReportResult report = document.Report;

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(36);
                page.DefaultTextStyle(style => style.FontFamily(Fonts.Lato).FontSize(9.5f).FontColor(Dark));

                page.Header().Element(header => ComposeReportHeader(header, document.CompanyName, document.CompanyLogo, "Şirket Raporu"));
                page.Content().PaddingVertical(14).Column(column =>
                {
                    column.Spacing(14);

                    // ---------- 1. SAYFA ----------
                    column.Item().Element(box => ComposeScopeBox(box, document));
                    column.Item().Element(cards => ComposeCards(cards, report));
                    column.Item().Element(departments => ComposeDepartments(departments, report));

                    // ---------- 2. SAYFA ----------
                    column.Item().PageBreak();
                    column.Item().Element(occupancy => ComposeOccupancy(occupancy, report.Occupancy));
                    column.Item().Row(row =>
                    {
                        row.Spacing(14);
                        if (report.Capacity is not null)
                        {
                            row.RelativeItem().Element(capacity => ComposeCapacity(capacity, report.Capacity));
                        }

                        row.RelativeItem().Element(pending => ComposePendingLeaves(pending, report.PendingLeaves));
                    });
                    column.Item().Element(office => ComposeOfficeNow(office, report.OfficeNow, document.GeneratedAt));
                });
                page.Footer().Element(footer => ComposeReportFooter(footer, document.GeneratedAt, document.PreparedBy));
            });
        })
            .WithMetadata(new DocumentMetadata
            {
                Title = $"Şirket Raporu · {document.ScopeName}",
                Author = document.CompanyName
            })
            .GeneratePdf();
    }

    // =====================================================================
    // 1. SAYFA: KAPSAM, KARTLAR, DEPARTMANLAR
    // =====================================================================

    private static void ComposeScopeBox(IContainer container, CompanyReportDocument document)
    {
        CompanyReportResult report = document.Report;

        container.Background(Stripe).Padding(12).Row(row =>
        {
            row.RelativeItem().Column(scope =>
            {
                scope.Item().Text(document.ScopeName).FontSize(16).Bold();
                scope.Item().PaddingTop(2).Text($"{report.DepartmentCount} departman, {report.PeopleCount} kişi").FontColor(Muted);
            });

            row.RelativeItem().AlignRight().Column(info =>
            {
                info.Spacing(2);
                info.Item().AlignRight().Text(text =>
                {
                    text.Span("Dönem: ").FontColor(Muted);
                    text.Span(PeriodText(report.From, report.To)).SemiBold();
                });

                info.Item().AlignRight().Text(text =>
                {
                    text.Span("Mesai: ").FontColor(Muted);
                    text.Span(WorkHoursText(report)).SemiBold();
                });

                info.Item().AlignRight().Text("Ortalamalar kişi başına, tamamlanmış iş günlerine göre.").FontSize(8).FontColor(Muted);
            });
        });
    }

    private static void ComposeCards(IContainer container, CompanyReportResult report)
    {
        CompanyReportCardsResult cards = report.Cards;

        string average = cards.AverageActiveSeconds is int seconds ? Duration(seconds) : "-";
        string onLeaveNames = cards.OnLeaveToday.Count switch
        {
            0 => "Kimse izinli değil",
            <= 3 => string.Join(", ", cards.OnLeaveToday),
            _ => $"{string.Join(", ", cards.OnLeaveToday.Take(3))} ve {cards.OnLeaveToday.Count - 3} kişi"
        };

        container.Row(row =>
        {
            row.Spacing(8);
            ComposeCard(row.RelativeItem(), "Ortalama aktif süre", average, "Kişi başı, günde", ActiveColor);
            ComposeCard(row.RelativeItem(), "Toplantı", $"{cards.MeetingCount} toplantı", $"Toplam {Duration(cards.MeetingSeconds)}", MeetingColor);
            ComposeCard(row.RelativeItem(), "Bugün izinli", $"{cards.OnLeaveToday.Count} kişi", onLeaveNames, LeaveColor);
            ComposeCard(row.RelativeItem(), "İzin günleri", $"{Days(cards.LeaveDays)} gün", "Onaylanan izinler", NeutralColor);
        });
    }

    private static void ComposeDepartments(IContainer container, CompanyReportResult report)
    {
        container.Border(0.75f).BorderColor(Divider).Padding(12).Column(column =>
        {
            column.Spacing(8);

            column.Item().Row(row =>
            {
                row.RelativeItem().Column(heading =>
                {
                    heading.Item().Text("Departman karşılaştırması").FontSize(12).Bold().FontColor(Navy);
                    heading.Item().Text($"Kişi başına günlük ortalama. Mesai {WorkHoursText(report)}.").FontSize(8).FontColor(Muted);
                });

                row.AutoItem().AlignBottom().Row(legend =>
                {
                    legend.Spacing(10);
                    ComposeLegend(legend.AutoItem(), ActiveColor, "Aktif");
                    ComposeLegend(legend.AutoItem(), MeetingColor, "Toplantıda");
                    ComposeLegend(legend.AutoItem(), CallColor, "Görüşmede");
                    ComposeLegend(legend.AutoItem(), AwayColor, "Uzakta");
                });
            });

            if (report.Departments.Count == 0)
            {
                column.Item().Height(40).AlignCenter().AlignMiddle().Text("Gösterilecek departman yok.").FontColor(Muted);
                return;
            }

            // Çubuk ölçeği: günlük planlanan mesai ya da en uzun departman (hangisi büyükse), tam saate yuvarlanır
            int plannedDaySeconds = PlannedDaySeconds(report);
            int longest = report.Departments.Max(d => d.AverageOnlineSeconds ?? 0);
            int scaleHours = Math.Max(1, (int)Math.Ceiling(Math.Max(plannedDaySeconds, longest) / 3600.0));
            int scaleSeconds = scaleHours * 3600;

            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn();
                    columns.ConstantColumn(36);
                    columns.ConstantColumn(BarAreaWidth + 58);
                    columns.ConstantColumn(50);
                    columns.ConstantColumn(50);
                });

                table.Header(header =>
                {
                    header.Cell().Element(HeaderCell).Text("Departman");
                    header.Cell().Element(HeaderCell).AlignRight().Text("Kişi");
                    header.Cell().Element(HeaderCell).Text($"Günlük süre (çubuk ölçeği 0 – {scaleHours} sa)");
                    header.Cell().Element(HeaderCell).AlignRight().Text("Toplantı");
                    header.Cell().Element(HeaderCell).AlignRight().Text("İzin");
                });

                foreach (DepartmentComparisonResult department in report.Departments)
                {
                    table.Cell().Element(BodyCell).Column(name =>
                    {
                        name.Item().Text(department.Name).SemiBold();
                        name.Item().Text(department.ManagerName ?? "Yönetici yok").FontSize(7.5f).FontColor(Muted);
                    });
                    table.Cell().Element(BodyCell).AlignRight().Text(department.PeopleCount.ToString());
                    table.Cell().Element(BodyCell).Element(bar => ComposeDepartmentBar(bar, department, scaleSeconds));
                    table.Cell().Element(BodyCell).AlignRight().Text(department.MeetingCount.ToString());
                    table.Cell().Element(BodyCell).AlignRight().Text($"{Days(department.LeaveDays)} gün");
                }
            });

            int inDepartments = report.Departments.Sum(d => d.PeopleCount);
            if (report.DepartmentId is null && report.PeopleCount > inDepartments)
            {
                column.Item().Text($"{report.PeopleCount - inDepartments} kişi bir departmana bağlı değil; kartlara dahil, tabloda yok.")
                    .FontSize(7.5f).Italic().FontColor(Muted);
            }
        });
    }

    // Üst üste çubuk (aktif, toplantıda, görüşmede, uzakta) + toplam süre; bütün satırlarda aynı ölçek
    private static void ComposeDepartmentBar(IContainer container, DepartmentComparisonResult department, int scaleSeconds)
    {
        if (department.AverageOnlineSeconds is not int online)
        {
            container.AlignMiddle().Text("Kayıt yok").FontColor(Muted);
            return;
        }

        container.AlignMiddle().Row(row =>
        {
            row.ConstantItem(BarAreaWidth).Height(12).Row(bar =>
            {
                // Yuvarlama yüzünden çubuk alanı taşmasın (QuestPDF sığmayan öğede hata verir)
                float remaining = BarAreaWidth;
                foreach ((int? seconds, string color) in new[]
                         {
                             (department.AveragePureActiveSeconds, ActiveColor),
                             (department.AverageMeetingSeconds, MeetingColor),
                             (department.AverageCallSeconds, CallColor),
                             (department.AverageAwaySeconds, AwayColor)
                         })
                {
                    float width = Math.Min(remaining, BarAreaWidth * (seconds ?? 0) / scaleSeconds);
                    if (width >= 0.5f)
                    {
                        bar.ConstantItem(width).Background(color);
                        remaining -= width;
                    }
                }

                bar.RelativeItem();
            });

            row.RelativeItem().PaddingLeft(6).AlignMiddle().Text(Duration(online)).FontSize(8.5f).SemiBold();
        });
    }

    private static IContainer HeaderCell(IContainer container)
    {
        return container.BorderBottom(0.75f).BorderColor(Dark).PaddingVertical(4).PaddingHorizontal(2)
            .DefaultTextStyle(style => style.FontSize(8).SemiBold().FontColor(Muted));
    }

    private static IContainer BodyCell(IContainer container)
    {
        return container.BorderBottom(0.5f).BorderColor(Divider).PaddingVertical(6).PaddingHorizontal(2).AlignMiddle();
    }

    // =====================================================================
    // 2. SAYFA: DOLULUK, KAPASİTE, BEKLEYEN İZİNLER, ŞU AN OFİSTE
    // =====================================================================

    private static void ComposeOccupancy(IContainer container, OccupancyResult occupancy)
    {
        container.Border(0.75f).BorderColor(Divider).Padding(12).Column(column =>
        {
            column.Spacing(8);
            column.Item().Text("Ofis doluluğu").FontSize(12).Bold().FontColor(Navy);
            column.Item().Text($"Saat saat çevrimiçi olanların oranı, son 4 haftanın ortalaması ({PeriodText(occupancy.From, occupancy.To)}). "
                               + "Paydada o saatte çalışması gerekenler var; izinliler ve öğle arası girmez.")
                .FontSize(8).FontColor(Muted);

            if (occupancy.Cells.Count == 0)
            {
                column.Item().Height(50).AlignCenter().AlignMiddle().Text("Son 4 haftada kayıt yok.").FontColor(Muted);
                return;
            }

            List<DayOfWeek> days = occupancy.Cells.Select(c => c.DayOfWeek).Distinct().OrderBy(d => ((int)d + 6) % 7).ToList();
            int firstHour = occupancy.Cells.Min(c => c.Hour);
            int lastHour = occupancy.Cells.Max(c => c.Hour);
            float height = HeatHeaderHeight + days.Count * (HeatCellHeight + HeatGap);

            column.Item().Height(height).Svg(size => BuildHeatmapSvg(size.Width, occupancy, days, firstHour, lastHour));

            // Açıklama: 5 ton
            column.Item().Row(legend =>
            {
                legend.AutoItem().AlignMiddle().Text("%60'tan az").FontSize(7.5f).FontColor(Muted);
                foreach (string color in HeatColors)
                {
                    legend.ConstantItem(24).AlignMiddle().PaddingLeft(2).Height(8).Background(color);
                }
                legend.AutoItem().PaddingLeft(4).AlignMiddle().Text("%90 ve üstü").FontSize(7.5f).FontColor(Muted);
            });

            if (occupancy.Busiest is not null && occupancy.Emptiest is not null)
            {
                column.Item().Text(text =>
                {
                    text.Span("En dolu saat ").FontColor(Muted);
                    text.Span(CellText(occupancy.Busiest)).SemiBold();
                    text.Span(", en boş saat ").FontColor(Muted);
                    text.Span(CellText(occupancy.Emptiest)).SemiBold();
                    text.Span(".").FontColor(Muted);
                });
            }
        });
    }

    // Gün x saat ızgarası. Koordinatlar nokta (pt); sayılar InvariantCulture (F).
    private static string BuildHeatmapSvg(float width, OccupancyResult occupancy, List<DayOfWeek> days, int firstHour, int lastHour)
    {
        int hourCount = lastHour - firstHour + 1;
        float cellWidth = (width - HeatLabelWidth - HeatGap * hourCount) / hourCount;
        float height = HeatHeaderHeight + days.Count * (HeatCellHeight + HeatGap);
        Dictionary<(DayOfWeek, int), OccupancyCellResult> cells = occupancy.Cells.ToDictionary(c => (c.DayOfWeek, c.Hour));

        var svg = new StringBuilder();
        svg.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{F(width)}\" height=\"{F(height)}\" viewBox=\"0 0 {F(width)} {F(height)}\">");
        svg.Append("<g font-family=\"Lato\" font-size=\"7.5\">");

        // Saat başlıkları
        for (int i = 0; i < hourCount; i++)
        {
            float x = HeatLabelWidth + HeatGap + i * (cellWidth + HeatGap) + cellWidth / 2;
            svg.Append($"<text x=\"{F(x)}\" y=\"9\" text-anchor=\"middle\" fill=\"{Muted}\">{firstHour + i:00}</text>");
        }

        for (int row = 0; row < days.Count; row++)
        {
            float y = HeatHeaderHeight + row * (HeatCellHeight + HeatGap);
            svg.Append($"<text x=\"0\" y=\"{F(y + HeatCellHeight / 2 + 2.5f)}\" fill=\"{Dark}\">{DayShortNames[(int)days[row]]}</text>");

            for (int i = 0; i < hourCount; i++)
            {
                float x = HeatLabelWidth + HeatGap + i * (cellWidth + HeatGap);
                if (!cells.TryGetValue((days[row], firstHour + i), out OccupancyCellResult? cell))
                {
                    svg.Append($"<rect x=\"{F(x)}\" y=\"{F(y)}\" width=\"{F(cellWidth)}\" height=\"{F(HeatCellHeight)}\" rx=\"3\" fill=\"{EmptyCellColor}\"/>");
                    continue;
                }

                int level = HeatLevel(cell.Ratio);
                bool isBusiest = occupancy.Busiest is not null
                                 && cell.DayOfWeek == occupancy.Busiest.DayOfWeek && cell.Hour == occupancy.Busiest.Hour;
                string stroke = isBusiest ? $" stroke=\"{Dark}\" stroke-width=\"1.5\"" : string.Empty;
                string textColor = level >= 3 ? "#FFFFFF" : Dark;

                svg.Append($"<rect x=\"{F(x)}\" y=\"{F(y)}\" width=\"{F(cellWidth)}\" height=\"{F(HeatCellHeight)}\" rx=\"3\" fill=\"{HeatColors[level]}\"{stroke}/>");
                svg.Append($"<text x=\"{F(x + cellWidth / 2)}\" y=\"{F(y + HeatCellHeight / 2 + 2.5f)}\" text-anchor=\"middle\" fill=\"{textColor}\">%{Percent(cell.Ratio)}</text>");
            }
        }

        svg.Append("</g></svg>");
        return svg.ToString();
    }

    private static void ComposeCapacity(IContainer container, MeetingCapacityResult capacity)
    {
        container.Border(0.75f).BorderColor(Divider).Padding(12).Column(column =>
        {
            column.Spacing(6);
            column.Item().Row(row =>
            {
                row.RelativeItem().Text("Toplantı kapasitesi").FontSize(11).Bold().FontColor(Navy);
                row.AutoItem().AlignBottom().Text($"Sınır {capacity.Capacity} kişi").FontSize(8).FontColor(Muted);
            });

            // Doluluk çubuğu: en kalabalık toplantı / sınır
            float filled = capacity.Capacity > 0 ? Math.Min(1f, (float)capacity.LargestMeetingAttended / capacity.Capacity) : 0f;
            column.Item().Height(6).Row(bar =>
            {
                if (filled > 0)
                {
                    bar.RelativeItem(filled).Background(MeetingColor);
                }
                if (filled < 1)
                {
                    bar.RelativeItem(1 - filled).Background("#E9E3FD");
                }
            });

            string sentence = capacity.LargestMeetingAttended == 0
                ? "Bu dönemde katılımlı toplantı yok."
                : $"Dönemin en kalabalık toplantısı {capacity.LargestMeetingAttended} kişiydi"
                  + (capacity.LargestMeetingTitle is null ? "." : $" ({capacity.LargestMeetingTitle}).")
                  + $" {capacity.MeetingsAtCapacity} toplantı sınıra dayandı.";
            column.Item().Text(sentence).FontSize(8.5f);
        });
    }

    private static void ComposePendingLeaves(IContainer container, PendingLeavesResult pending)
    {
        container.Border(0.75f).BorderColor(Divider).Padding(12).Column(column =>
        {
            column.Spacing(6);
            column.Item().Row(row =>
            {
                row.RelativeItem().Text("Bekleyen izinler").FontSize(11).Bold().FontColor(Navy);
                row.AutoItem().AlignBottom().Text($"{pending.Total} talep").FontSize(8).FontColor(Muted);
            });
            column.Item().Row(row =>
            {
                row.RelativeItem().Text("İK onayında");
                row.AutoItem().Text(pending.AtHumanResources.ToString()).SemiBold();
            });
            column.Item().Row(row =>
            {
                row.RelativeItem().Text("Yöneticilerin onayında");
                row.AutoItem().Text(pending.AtManagers.ToString()).SemiBold();
            });
        });
    }

    // Canlı durum: PDF'in oluşturulduğu ana göre (kağıtta "şu an" yanıltıcı olmasın diye tarih ve saatle)
    private static void ComposeOfficeNow(IContainer container, OfficeNowResult office, DateTime generatedAt)
    {
        container.Border(0.75f).BorderColor(Divider).Padding(12).Column(column =>
        {
            column.Spacing(8);
            column.Item().Row(row =>
            {
                row.RelativeItem().Text("Şu an ofiste").FontSize(11).Bold().FontColor(Navy);
                row.AutoItem().AlignBottom().Text($"{generatedAt:dd.MM.yyyy HH:mm} itibarıyla · {office.PeopleCount} kişi").FontSize(8).FontColor(Muted);
            });

            if (office.Counts.Count == 0)
            {
                column.Item().Text("Kapsamda kimse yok.").FontColor(Muted);
                return;
            }

            int total = office.Counts.Sum(c => c.Count);
            column.Item().Height(18).Row(bar =>
            {
                bar.Spacing(2);
                foreach (PresenceCountResult count in office.Counts)
                {
                    IContainer segment = bar.RelativeItem(count.Count).Background(PresenceColor(count.Status));

                    // Sayı sadece yeterince geniş dilimde (dar dilimde yazı sığmaz); sayılar açıklamada da var
                    if (count.Count * 10 >= total)
                    {
                        segment.PaddingLeft(5).AlignMiddle().Text(count.Count.ToString()).FontSize(8).Bold().FontColor("#FFFFFF");
                    }
                }
            });

            // Inlined: sığmazsa alt satıra geçer (8 durumun hepsi aynı satıra sığmayabilir)
            column.Item().Inlined(legend =>
            {
                legend.Spacing(10);
                foreach (PresenceCountResult count in office.Counts)
                {
                    ComposeLegend(legend.Item(), PresenceColor(count.Status), $"{PresenceName(count.Status)} {count.Count}");
                }
            });
        });
    }

    // =====================================================================
    // YARDIMCILAR
    // =====================================================================

    private static string WorkHoursText(CompanyReportResult report)
    {
        string text = $"{report.WorkStartTime:HH\\:mm} – {report.WorkEndTime:HH\\:mm}";
        if (report.LunchStartTime is TimeOnly lunchStart && report.LunchEndTime is TimeOnly lunchEnd)
        {
            text += $" (öğle arası {lunchStart:HH\\:mm} – {lunchEnd:HH\\:mm})";
        }

        return text;
    }

    // Tam iş gününde planlanan mesai: mesai aralığı eksi öğle arası
    private static int PlannedDaySeconds(CompanyReportResult report)
    {
        double seconds = (report.WorkEndTime - report.WorkStartTime).TotalSeconds;
        if (report.LunchStartTime is TimeOnly lunchStart && report.LunchEndTime is TimeOnly lunchEnd)
        {
            seconds -= (lunchEnd - lunchStart).TotalSeconds;
        }

        return (int)Math.Max(0, seconds);
    }

    private static int HeatLevel(decimal ratio)
    {
        return ratio < 0.6m ? 0
            : ratio < 0.7m ? 1
            : ratio < 0.8m ? 2
            : ratio < 0.9m ? 3
            : 4;
    }

    private static int Percent(decimal ratio)
    {
        return (int)Math.Round(ratio * 100);
    }

    // "Salı 11:00 (%96, ortalama 15 / 16 kişi)"
    private static string CellText(OccupancyCellResult cell)
    {
        string people = $"{cell.AverageOnlinePeople.ToString("0.#", Turkish)} / {cell.AverageExpectedPeople.ToString("0.#", Turkish)}";
        return $"{DayNames[(int)cell.DayOfWeek]} {cell.Hour:00}:00 (%{Percent(cell.Ratio)}, ortalama {people} kişi)";
    }

    // Durum renkleri ofis ekranıyla aynı
    private static string PresenceColor(PresenceStatus status)
    {
        return status switch
        {
            PresenceStatus.Available => "#15803D",
            PresenceStatus.Busy => "#B42318",
            PresenceStatus.InMeeting => "#6D28D9",
            PresenceStatus.Away => "#B54708",
            PresenceStatus.OnLeave => "#0F766E",
            PresenceStatus.InField => "#1D4ED8",
            PresenceStatus.InCall => "#0E7090",
            _ => "#667085"
        };
    }

    private static string PresenceName(PresenceStatus status)
    {
        return status switch
        {
            PresenceStatus.Available => "Müsait",
            PresenceStatus.Busy => "Meşgul",
            PresenceStatus.InMeeting => "Toplantıda",
            PresenceStatus.Away => "Uzakta",
            PresenceStatus.OnLeave => "İzinli",
            PresenceStatus.InField => "Sahada",
            PresenceStatus.InCall => "Görüşmede",
            _ => "Çevrimdışı"
        };
    }
}