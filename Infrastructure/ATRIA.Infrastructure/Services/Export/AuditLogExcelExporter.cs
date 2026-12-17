using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Domain.Enums;
using ClosedXML.Excel;

namespace ATRIA.Infrastructure.Services.Export;

// İşlem kaydının kurumsal biçimli Excel dosyası (tek sayfa "Kayıtlar"). Ortak görünüm ExcelLayout'ta.
// Kritik satırların önem hücresi kırmızı, Önemli olanlar turuncu. Değişiklikler ve ek bilgiler hücrede satır satır.
public class AuditLogExcelExporter : IAuditLogExcelExporter
{
    private const string TimeFormat = "dd.MM.yyyy HH:mm:ss";   // İşlem kaydında saniye de önemli

    private static readonly ExcelColumn[] Columns =
    [
        new("Kayıt no", 15),
        new("Zaman", 19),
        new("Olay", 28),
        new("Olay kodu", 28),
        new("Kategori", 18),
        new("Önem", 10),
        new("İşlemi yapan", 22),
        new("Rol", 20),
        new("Hedef", 24),
        new("Hedef ayrıntısı", 22),
        new("Özet", 36),
        new("Değişiklikler", 46),
        new("Ek bilgiler", 40),
        new("IP adresi", 18),
        new("Cihaz", 20)
    ];

    public byte[] Export(AuditLogExcelReport report)
    {
        using var workbook = new XLWorkbook();
        workbook.Properties.Author = "Atria";
        workbook.Properties.Title = $"{report.CompanyName} · İşlem kaydı";

        IXLWorksheet sheet = ExcelLayout.AddSheet(workbook, "Kayıtlar");

        string subtitle = $"Oluşturulma: {report.GeneratedAt:dd.MM.yyyy HH:mm} · {report.FilterDescription}";
        ExcelLayout.WriteTitle(sheet, $"{report.CompanyName} · İşlem kaydı", subtitle, report.CompanyLogo);
        ExcelLayout.WriteHeader(sheet, Columns);
        int lastRow = WriteRows(sheet, report.Rows);
        ExcelLayout.WriteTotal(sheet, lastRow + 2, $"Toplam: {report.Rows.Count} kayıt");
        ExcelLayout.FinishSheet(sheet, lastRow, Columns.Length);

        return ExcelLayout.Save(workbook);
    }

    // Dönüş: son veri satırının numarası
    private static int WriteRows(IXLWorksheet sheet, IReadOnlyList<AuditLogExcelRow> rows)
    {
        int row = ExcelLayout.FirstDataRow;

        foreach (AuditLogExcelRow log in rows)
        {
            sheet.Cell(row, 1).Value = log.Number;

            IXLCell time = sheet.Cell(row, 2);
            time.Value = log.OccurredAt;
            time.Style.DateFormat.Format = TimeFormat;

            sheet.Cell(row, 3).Value = log.Title;
            sheet.Cell(row, 4).Value = log.EventCode;
            sheet.Cell(row, 5).Value = log.CategoryName;
            WriteSeverity(sheet.Cell(row, 6), log.Severity, log.SeverityName);
            sheet.Cell(row, 7).Value = log.ActorName;
            sheet.Cell(row, 8).Value = log.ActorRole;
            sheet.Cell(row, 9).Value = log.TargetName;
            sheet.Cell(row, 10).Value = log.TargetDetail ?? string.Empty;
            sheet.Cell(row, 11).Value = log.Summary ?? string.Empty;
            sheet.Cell(row, 12).Value = log.Changes;
            sheet.Cell(row, 13).Value = log.Details;
            sheet.Cell(row, 14).Value = log.IpAddress;
            sheet.Cell(row, 15).Value = log.Device ?? string.Empty;

            // Satır yüksekliği içeriğe göre (değişiklikler birden çok satır olabilir); yazılar üstten başlar
            IXLRange line = ExcelLayout.StyleDataRow(sheet, row, Columns.Length, height: null);
            line.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
            line.Style.Alignment.WrapText = true;

            row++;
        }

        return row - 1;
    }

    private static void WriteSeverity(IXLCell cell, AuditSeverity severity, string severityName)
    {
        cell.Value = severityName;

        if (severity == AuditSeverity.Critical)
        {
            cell.Style.Font.FontColor = ExcelLayout.Danger;
            cell.Style.Font.Bold = true;
        }
        else if (severity == AuditSeverity.Important)
        {
            cell.Style.Font.FontColor = ExcelLayout.Warning;
        }
    }
}