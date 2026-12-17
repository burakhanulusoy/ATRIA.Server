using ATRIA.Application.Contracts.Infrastructure;
using ClosedXML.Excel;

namespace ATRIA.Infrastructure.Services.Export;

// Yıllık izin defterinin Excel'i, iki sayfa: "Özet" (kişi başına bakiye) ve "İzin kayıtları" (her onaylı yıllık izin).
// Kararlar: proje notları, "İzin defteri kararları (16 Aralık 2026)". Ortak görünüm ExcelLayout'ta. Gün sütunları formülle toplanır.
public class LeaveLedgerExcelExporter : ILeaveLedgerExcelExporter
{
    private static readonly ExcelColumn[] SummaryColumns =
    [
        new("Ad Soyad", 26),
        new("Departman", 16),
        new("Ünvan", 22),
        new("İşe giriş", 12),
        new("Hizmet süresi", 13),
        new("Yılın hakkı", 10),
        new("Devir", 9),
        new("Düzeltme", 10),
        new("Kullanılan", 10),
        new("Kalan", 9),
        new("Onay bekleyen", 10)
    ];

    private static readonly ExcelColumn[] EntryColumns =
    [
        new("Ad Soyad", 26),
        new("Departman", 16),
        new("İzne başlama", 13),
        new("Bitiş", 12),
        new("İşe dönüş", 14),
        new("Gün", 8),
        new("Yarım gün", 13),
        new("Onaylayan", 22),
        new("Onay tarihi", 16)
    ];

    // Toplam satırında formülle toplanan gün sütunları
    private static readonly int[] SummaryDayColumns = [6, 7, 8, 9, 10, 11];
    private const int EntryDayColumn = 6;

    public byte[] Export(LeaveLedgerDocument document)
    {
        using var workbook = new XLWorkbook();
        workbook.Properties.Author = "Atria";
        workbook.Properties.Title = $"{document.CompanyName} · Yıllık izin defteri {document.Year}";

        string subtitle = $"{document.ScopeName} · {document.Year} · Sadece yıllık izin · "
                          + $"Hazırlayan: {document.PreparedBy}, {document.GeneratedAt:dd.MM.yyyy HH:mm}";

        IXLWorksheet summarySheet = ExcelLayout.AddSheet(workbook, "Özet");
        ExcelLayout.WriteTitle(summarySheet, $"{document.CompanyName} · Yıllık izin defteri {document.Year}", subtitle, document.CompanyLogo);
        ExcelLayout.WriteHeader(summarySheet, SummaryColumns);
        int lastSummaryRow = WriteSummaryRows(summarySheet, document.People);
        WriteTotal(summarySheet, lastSummaryRow, $"Toplam: {document.People.Count} kişi", document.People.Count, SummaryDayColumns);
        ExcelLayout.FinishSheet(summarySheet, lastSummaryRow, SummaryColumns.Length);

        IXLWorksheet entrySheet = ExcelLayout.AddSheet(workbook, "İzin kayıtları");
        ExcelLayout.WriteTitle(entrySheet, $"{document.CompanyName} · Yıllık izin kayıtları {document.Year}", subtitle, document.CompanyLogo);
        ExcelLayout.WriteHeader(entrySheet, EntryColumns);
        int entryCount = document.People.Sum(p => p.Entries.Count);
        int lastEntryRow = WriteEntryRows(entrySheet, document.People);
        WriteTotal(entrySheet, lastEntryRow, $"Toplam: {entryCount} izin", entryCount, [EntryDayColumn]);
        ExcelLayout.FinishSheet(entrySheet, lastEntryRow, EntryColumns.Length);

        return ExcelLayout.Save(workbook);
    }

    // Dönüş: son veri satırının numarası
    private static int WriteSummaryRows(IXLWorksheet sheet, IReadOnlyList<LeaveLedgerPerson> people)
    {
        int row = ExcelLayout.FirstDataRow;
        foreach (LeaveLedgerPerson person in people)
        {
            sheet.Cell(row, 1).Value = person.IsClosed ? $"{person.FullName} (Ayrıldı)" : person.FullName;
            sheet.Cell(row, 2).Value = person.DepartmentName ?? string.Empty;
            sheet.Cell(row, 3).Value = person.Title;
            ExcelLayout.SetDate(sheet.Cell(row, 4), person.EmploymentStartDate);
            sheet.Cell(row, 5).Value = person.ServiceLength ?? string.Empty;
            ExcelLayout.SetDecimal(sheet.Cell(row, 6), person.Entitlement);
            ExcelLayout.SetDecimal(sheet.Cell(row, 7), person.CarriedOver);
            ExcelLayout.SetDecimal(sheet.Cell(row, 8), person.Adjustments);
            ExcelLayout.SetDecimal(sheet.Cell(row, 9), person.Used);
            ExcelLayout.SetDecimal(sheet.Cell(row, 10), person.Remaining);
            ExcelLayout.SetDecimal(sheet.Cell(row, 11), person.Pending);

            IXLRange line = ExcelLayout.StyleDataRow(sheet, row, SummaryColumns.Length);
            if (person.IsClosed)
            {
                line.Style.Font.FontColor = ExcelLayout.Muted;
            }

            // Kalan eksiye düştüyse (fazla kullanım) kırmızı
            if (person.Remaining < 0)
            {
                sheet.Cell(row, 10).Style.Font.FontColor = ExcelLayout.Danger;
                sheet.Cell(row, 10).Style.Font.Bold = true;
            }

            row++;
        }

        return row - 1;
    }

    private static int WriteEntryRows(IXLWorksheet sheet, IReadOnlyList<LeaveLedgerPerson> people)
    {
        int row = ExcelLayout.FirstDataRow;
        foreach (LeaveLedgerPerson person in people)
        {
            foreach (LeaveLedgerEntry entry in person.Entries)
            {
                sheet.Cell(row, 1).Value = person.IsClosed ? $"{person.FullName} (Ayrıldı)" : person.FullName;
                sheet.Cell(row, 2).Value = person.DepartmentName ?? string.Empty;
                ExcelLayout.SetDate(sheet.Cell(row, 3), entry.StartDate);
                ExcelLayout.SetDate(sheet.Cell(row, 4), entry.EndDate);

                // Sabah yarım gün izinde dönüş aynı gün 13:00
                if (entry.ReturnsAtNoon)
                {
                    ExcelLayout.SetDateTime(sheet.Cell(row, 5), entry.ReturnDate.ToDateTime(new TimeOnly(13, 0)));
                }
                else
                {
                    ExcelLayout.SetDate(sheet.Cell(row, 5), entry.ReturnDate);
                }

                ExcelLayout.SetDecimal(sheet.Cell(row, 6), entry.Days);
                sheet.Cell(row, 7).Value = entry.HalfDayName ?? string.Empty;
                sheet.Cell(row, 8).Value = entry.ApprovedBy ?? string.Empty;
                if (entry.ApprovedAt is DateTime approvedAt)
                {
                    ExcelLayout.SetDateTime(sheet.Cell(row, 9), approvedAt);
                }

                ExcelLayout.StyleDataRow(sheet, row, EntryColumns.Length);
                row++;
            }
        }

        return row - 1;
    }

    // En alt: "Toplam: ..." ve gün sütunlarının SUM formülü
    private static void WriteTotal(IXLWorksheet sheet, int lastRow, string text, int count, int[] dayColumns)
    {
        int totalRow = lastRow + 2;
        ExcelLayout.WriteTotal(sheet, totalRow, text);
        if (count == 0)
        {
            return;
        }

        foreach (int column in dayColumns)
        {
            IXLCell cell = sheet.Cell(totalRow, column);
            string letter = XLHelper.GetColumnLetterFromNumber(column);
            cell.FormulaA1 = $"SUM({letter}{ExcelLayout.FirstDataRow}:{letter}{lastRow})";
            cell.Style.NumberFormat.Format = "General";
            cell.Style.Font.Bold = true;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }
    }
}