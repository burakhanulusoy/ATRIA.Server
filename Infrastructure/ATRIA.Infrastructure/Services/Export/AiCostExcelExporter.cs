using ATRIA.Application.Contracts.Infrastructure;
using ClosedXML.Excel;

namespace ATRIA.Infrastructure.Services.Export;

// Yapay zekâ masraflarının Excel'i, iki sayfa: "Şirketler" (şirket başına satır) ve "Günlük" (gün, şirket, iş, model, anahtar).
// Ortak görünüm ExcelLayout'ta. Tutarlar gerçek sayıdır, Excel'de toplanabilir.
public class AiCostExcelExporter : IAiCostExcelExporter
{
    private const string MoneyFormat = "\"$\"#,##0.00";
    private const string SmallMoneyFormat = "\"$\"#,##0.0000";   // Bir günün tek işi bir sentin altında olabilir

    private static readonly ExcelColumn[] CompanyColumns =
    [
        new("Şirket", 34),
        new("Kod", 14),
        new("Paket", 14),
        new("Durum", 22),
        new("Harcama", 14),
        new("Önceki dönem", 14),
        new("İstek", 10),
        new("Aylık sınır", 14),
        new("Kullanılan %", 13)
    ];

    private static readonly ExcelColumn[] DayColumns =
    [
        new("Gün", 13),
        new("Şirket", 34),
        new("İş", 24),
        new("Model", 26),
        new("Anahtar", 24),
        new("İstek", 10),
        new("Tutar", 14)
    ];

    public byte[] Export(AiCostExcelReport report)
    {
        using var workbook = new XLWorkbook();
        workbook.Properties.Author = "Atria";
        workbook.Properties.Title = $"Yapay zekâ masrafları · {report.MonthText}";

        string subtitle = $"Oluşturulma: {report.GeneratedAt:dd.MM.yyyy HH:mm} · Tutarlar dolar, faturada küçük farklar olabilir";

        IXLWorksheet companySheet = ExcelLayout.AddSheet(workbook, "Şirketler");
        ExcelLayout.WriteTitle(companySheet, $"Yapay zekâ masrafları · {report.MonthText}", subtitle, logo: null);
        ExcelLayout.WriteHeader(companySheet, CompanyColumns);
        int lastCompanyRow = WriteCompanies(companySheet, report.Companies);
        ExcelLayout.WriteTotal(companySheet, lastCompanyRow + 2, "Toplam (panel denemeleri dahil)");
        SetMoney(companySheet.Cell(lastCompanyRow + 2, 5), report.TotalUsd, MoneyFormat);
        ExcelLayout.FinishSheet(companySheet, lastCompanyRow, CompanyColumns.Length);

        IXLWorksheet daySheet = ExcelLayout.AddSheet(workbook, "Günlük");
        ExcelLayout.WriteTitle(daySheet, $"Günlük masraf · {report.MonthText}", subtitle, logo: null);
        ExcelLayout.WriteHeader(daySheet, DayColumns);
        int lastDayRow = WriteDays(daySheet, report.Days);
        ExcelLayout.WriteTotal(daySheet, lastDayRow + 2, "Toplam");
        SetMoney(daySheet.Cell(lastDayRow + 2, 7), report.TotalUsd, SmallMoneyFormat);
        ExcelLayout.FinishSheet(daySheet, lastDayRow, DayColumns.Length);

        return ExcelLayout.Save(workbook);
    }

    // Dönüş: son veri satırının numarası
    private static int WriteCompanies(IXLWorksheet sheet, IReadOnlyList<AiCompanyCostExcelRow> companies)
    {
        int row = ExcelLayout.FirstDataRow;
        foreach (AiCompanyCostExcelRow company in companies)
        {
            sheet.Cell(row, 1).Value = company.CompanyName;
            sheet.Cell(row, 2).Value = company.CompanyCode;
            sheet.Cell(row, 3).Value = company.PlanText;
            sheet.Cell(row, 4).Value = company.StatusText;
            SetMoney(sheet.Cell(row, 5), company.SpentUsd, MoneyFormat);
            SetMoney(sheet.Cell(row, 6), company.PreviousUsd, MoneyFormat);
            ExcelLayout.SetNumber(sheet.Cell(row, 7), company.RequestCount);
            SetMoney(sheet.Cell(row, 8), company.LimitUsd, MoneyFormat);
            ExcelLayout.SetNumber(sheet.Cell(row, 9), company.PercentUsed);

            // Sınırı dolan kırmızı, %80'i geçen turuncu
            if (company.PercentUsed >= 80)
            {
                sheet.Cell(row, 9).Style.Font.Bold = true;
                sheet.Cell(row, 9).Style.Font.FontColor = company.PercentUsed >= 100 ? ExcelLayout.Danger : ExcelLayout.Warning;
            }

            ExcelLayout.StyleDataRow(sheet, row, CompanyColumns.Length);
            row++;
        }

        return row - 1;
    }

    private static int WriteDays(IXLWorksheet sheet, IReadOnlyList<AiDailyCostExcelRow> days)
    {
        int row = ExcelLayout.FirstDataRow;
        foreach (AiDailyCostExcelRow day in days)
        {
            ExcelLayout.SetDate(sheet.Cell(row, 1), day.Day);
            sheet.Cell(row, 2).Value = day.CompanyName;
            sheet.Cell(row, 3).Value = day.JobName;
            sheet.Cell(row, 4).Value = day.Model;
            sheet.Cell(row, 5).Value = day.ApiKeyName;
            ExcelLayout.SetNumber(sheet.Cell(row, 6), day.RequestCount);
            SetMoney(sheet.Cell(row, 7), day.CostUsd, SmallMoneyFormat);

            ExcelLayout.StyleDataRow(sheet, row, DayColumns.Length);
            row++;
        }

        return row - 1;
    }

    private static void SetMoney(IXLCell cell, decimal value, string format)
    {
        cell.Value = value;
        cell.Style.NumberFormat.Format = format;
        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
    }
}