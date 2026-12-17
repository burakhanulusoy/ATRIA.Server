using ATRIA.Application.Contracts.Infrastructure;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using static ATRIA.Infrastructure.Services.Export.ReportPdfParts;

namespace ATRIA.Infrastructure.Services.Export;

// Yıllık izin defteri PDF'i (QuestPDF): kişi başına bir "Yıllık İzin Kayıt Belgesi", toplu belgede her kişi yeni sayfadan.
// Kararlar: proje notları, "İzin defteri kararları (16 Aralık 2026)". Üst ve alt satır diğer raporlarla ortak (ReportPdfParts).
// Kişi sayfası: kişi kutusu, bakiye kartları, düzeltmeler, izin kayıtları tablosu, imza alanları (çalışan, İK, işveren).
public class LeaveLedgerPdfRenderer : ILeaveLedgerPdfRenderer
{
    private const string EntitlementColor = "#3443C9";
    private const string CarryColor = "#7A5AF8";
    private const string AdjustmentColor = "#98A2B3";
    private const string UsedColor = "#F79009";
    private const string RemainingColor = "#12B76A";

    public byte[] Render(LeaveLedgerDocument document)
    {
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(36);
                page.DefaultTextStyle(style => style.FontFamily(Fonts.Lato).FontSize(9.5f).FontColor(Dark));

                page.Header().Element(header => ComposeReportHeader(header, document.CompanyName, document.CompanyLogo, "Yıllık İzin Defteri"));
                page.Content().PaddingVertical(14).Column(column =>
                {
                    if (document.People.Count == 0)
                    {
                        column.Item().PaddingTop(40).AlignCenter().Text($"{document.ScopeName}: {document.Year} yılı için defteri çıkarılacak kişi yok.")
                            .FontColor(Muted);
                        return;
                    }

                    for (int i = 0; i < document.People.Count; i++)
                    {
                        if (i > 0)
                        {
                            column.Item().PageBreak();
                        }

                        LeaveLedgerPerson person = document.People[i];
                        column.Item().Element(personPage => ComposePerson(personPage, document, person));
                    }
                });
                page.Footer().Element(footer => ComposeReportFooter(footer, document.GeneratedAt, document.PreparedBy));
            });
        })
            .WithMetadata(new DocumentMetadata
            {
                Title = $"Yıllık İzin Defteri {document.Year} · {document.ScopeName}",
                Author = document.CompanyName
            })
            .GeneratePdf();
    }

    private static void ComposePerson(IContainer container, LeaveLedgerDocument document, LeaveLedgerPerson person)
    {
        container.Column(column =>
        {
            column.Spacing(14);

            column.Item().Column(title =>
            {
                title.Item().Text($"Yıllık İzin Kayıt Belgesi · {document.Year}").FontSize(14).Bold().FontColor(Navy);
                title.Item().Text("Yıllık Ücretli İzin Yönetmeliği'ne göre tutulur. Sadece yıllık izin; diğer izin türleri bu belgeye girmez.")
                    .FontSize(8).FontColor(Muted);
            });

            column.Item().Element(box => ComposePersonBox(box, person));
            column.Item().Element(cards => ComposeBalance(cards, document.Year, person));

            if (person.AdjustmentRows.Count > 0)
            {
                column.Item().Element(adjustments => ComposeAdjustments(adjustments, person));
            }

            column.Item().Element(entries => ComposeEntries(entries, person));

            // İmza alanları bölünmesin: sığmazsa bir sonraki sayfaya bütün olarak geçer
            column.Item().ShowEntire().Element(signatures => ComposeSignatures(signatures, document, person));
        });
    }

    private static void ComposePersonBox(IContainer container, LeaveLedgerPerson person)
    {
        container.Background(Stripe).Padding(12).Row(row =>
        {
            row.RelativeItem().Column(name =>
            {
                name.Item().Text(text =>
                {
                    text.Span(person.FullName).FontSize(16).Bold();
                    if (person.IsClosed)
                    {
                        text.Span("  Ayrıldı").FontSize(9).SemiBold().FontColor(Danger);
                    }
                });

                string subtitle = person.DepartmentName is null ? person.Title : $"{person.Title} · {person.DepartmentName}";
                name.Item().PaddingTop(2).Text(subtitle).FontColor(Muted);
            });

            row.RelativeItem().AlignRight().Column(info =>
            {
                info.Spacing(2);
                InfoLine(info.Item(), "T.C. kimlik no", person.MaskedNationalId ?? "-");
                InfoLine(info.Item(), "İşe giriş", person.EmploymentStartDate?.ToString("dd.MM.yyyy") ?? "-");
                InfoLine(info.Item(), "Hizmet süresi", person.ServiceLength ?? "-");
            });
        });
    }

    private static void InfoLine(IContainer container, string label, string value)
    {
        container.AlignRight().Text(text =>
        {
            text.Span($"{label}: ").FontColor(Muted);
            text.Span(value).SemiBold();
        });
    }

    private static void ComposeBalance(IContainer container, int year, LeaveLedgerPerson person)
    {
        string remainingSub = person.Pending > 0
            ? $"Onay bekleyen {Days(person.Pending)} gün"
            : "Kullanılmayan gün devreder";

        container.Row(row =>
        {
            row.Spacing(8);
            ComposeCard(row.RelativeItem(), "Yılın hakkı", $"{Days(person.Entitlement)} gün", $"{year} yılı", EntitlementColor);
            ComposeCard(row.RelativeItem(), "Devir", $"{Days(person.CarriedOver)} gün", $"{year - 1} yılından", CarryColor);
            ComposeCard(row.RelativeItem(), "Düzeltme", $"{Signed(person.Adjustments)} gün", "İK düzeltmeleri", AdjustmentColor);
            ComposeCard(row.RelativeItem(), "Kullanılan", $"{Days(person.Used)} gün", "Onaylı yıllık izin", UsedColor);
            ComposeCard(row.RelativeItem(), "Kalan", $"{Days(person.Remaining)} gün", remainingSub, RemainingColor);
        });
    }

    private static void ComposeAdjustments(IContainer container, LeaveLedgerPerson person)
    {
        container.Column(column =>
        {
            column.Item().Element(heading => ComposeSectionTitle(heading, "Düzeltmeler"));
            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.ConstantColumn(70);
                    columns.ConstantColumn(50);
                    columns.RelativeColumn();
                    columns.ConstantColumn(110);
                });

                table.Header(header =>
                {
                    header.Cell().Element(HeaderCell).Text("Tarih");
                    header.Cell().Element(HeaderCell).AlignRight().Text("Gün");
                    header.Cell().Element(HeaderCell).Text("Gerekçe");
                    header.Cell().Element(HeaderCell).Text("Yapan");
                });

                foreach (LeaveLedgerAdjustment adjustment in person.AdjustmentRows)
                {
                    table.Cell().Element(BodyCell).Text(adjustment.Date.ToString("dd.MM.yyyy"));
                    table.Cell().Element(BodyCell).AlignRight().Text(Signed(adjustment.Days));
                    table.Cell().Element(BodyCell).Text(adjustment.Reason);
                    table.Cell().Element(BodyCell).Text(adjustment.AdjustedBy).FontColor(Muted);
                }
            });
        });
    }

    private static void ComposeEntries(IContainer container, LeaveLedgerPerson person)
    {
        container.Column(column =>
        {
            column.Item().Element(heading => ComposeSectionTitle(heading, "İzin kayıtları"));

            if (person.Entries.Count == 0)
            {
                column.Item().Text("Bu yıl kullanılan yıllık izin yok.").FontColor(Muted);
                return;
            }

            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.ConstantColumn(24);
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                    columns.RelativeColumn(1.2f);
                    columns.ConstantColumn(80);
                    columns.RelativeColumn(1.3f);
                });

                table.Header(header =>
                {
                    header.Cell().Element(HeaderCell).Text("No");
                    header.Cell().Element(HeaderCell).Text("İzne başlama");
                    header.Cell().Element(HeaderCell).Text("Bitiş");
                    header.Cell().Element(HeaderCell).Text("İşe dönüş");
                    header.Cell().Element(HeaderCell).AlignRight().Text("Gün");
                    header.Cell().Element(HeaderCell).Text("Onay");
                });

                int number = 1;
                foreach (LeaveLedgerEntry entry in person.Entries)
                {
                    string days = entry.HalfDayName is null ? Days(entry.Days) : $"{Days(entry.Days)} · {entry.HalfDayName}";
                    string returnDate = entry.ReturnsAtNoon ? $"{entry.ReturnDate:dd.MM.yyyy} 13:00" : entry.ReturnDate.ToString("dd.MM.yyyy");
                    string approval = entry.ApprovedAt is DateTime approvedAt ? approvedAt.ToString("dd.MM.yyyy") : "-";

                    table.Cell().Element(BodyCell).Text(number.ToString()).FontColor(Muted);
                    table.Cell().Element(BodyCell).Text(entry.StartDate.ToString("dd.MM.yyyy ddd", Turkish));
                    table.Cell().Element(BodyCell).Text(entry.EndDate.ToString("dd.MM.yyyy ddd", Turkish));
                    table.Cell().Element(BodyCell).Text(returnDate);
                    table.Cell().Element(BodyCell).AlignRight().Text(days);
                    table.Cell().Element(BodyCell).Text(text =>
                    {
                        text.Span(approval);
                        if (entry.ApprovedBy is not null)
                        {
                            text.Span($" · {entry.ApprovedBy}").FontSize(8).FontColor(Muted);
                        }
                    });
                    number++;
                }
            });

            column.Item().BorderTop(0.75f).BorderColor(Dark).PaddingTop(4).Row(row =>
            {
                row.RelativeItem().Text($"Toplam {person.Entries.Count} izin").SemiBold();
                row.AutoItem().Text($"{Days(person.Used)} gün").SemiBold();
            });
        });
    }

    // Üç imza alanı: çalışan (adı yazılı), İK yetkilisi (boş), işveren / işveren vekili (şirket adı, kaşe yeri)
    private static void ComposeSignatures(IContainer container, LeaveLedgerDocument document, LeaveLedgerPerson person)
    {
        container.PaddingTop(10).Row(row =>
        {
            row.Spacing(10);
            ComposeSignatureBox(row.RelativeItem(), "Çalışan", person.FullName, "İmza");
            ComposeSignatureBox(row.RelativeItem(), "İK yetkilisi", null, "İmza");
            ComposeSignatureBox(row.RelativeItem(), "İşveren / işveren vekili", document.CompanyName, "İmza ve kaşe");
        });
    }

    private static void ComposeSignatureBox(IContainer container, string title, string? name, string signatureLabel)
    {
        container.Border(0.75f).BorderColor(Divider).Padding(10).Column(column =>
        {
            column.Spacing(10);
            column.Item().Text(title).SemiBold().FontColor(Navy);
            SignatureLine(column.Item(), "Ad soyad", name);
            column.Item().Height(34);
            SignatureLine(column.Item(), signatureLabel, null);
            SignatureLine(column.Item(), "Tarih", null);
        });
    }

    // Etiket + doluysa değer, boşsa üzerine yazılacak çizgi
    private static void SignatureLine(IContainer container, string label, string? value)
    {
        container.Row(row =>
        {
            row.ConstantItem(58).AlignBottom().Text(label).FontSize(8).FontColor(Muted);
            if (value is not null)
            {
                row.RelativeItem().AlignBottom().Text(value).FontSize(9);
            }
            else
            {
                row.RelativeItem().AlignBottom().PaddingBottom(2).LineHorizontal(0.5f).LineColor(Muted);
            }
        });
    }

    private static IContainer HeaderCell(IContainer container)
    {
        return container.BorderBottom(0.75f).BorderColor(Dark).PaddingVertical(4).PaddingHorizontal(2)
            .DefaultTextStyle(style => style.FontSize(8).SemiBold().FontColor(Muted));
    }

    private static IContainer BodyCell(IContainer container)
    {
        return container.BorderBottom(0.5f).BorderColor(Divider).PaddingVertical(4).PaddingHorizontal(2).AlignMiddle();
    }

    // +2, -1, 0 (düzeltmelerde işaret önemli)
    private static string Signed(decimal days)
    {
        return days > 0 ? $"+{Days(days)}" : Days(days);
    }
}