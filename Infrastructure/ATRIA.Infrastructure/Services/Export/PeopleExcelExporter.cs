using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Enums;
using ClosedXML.Excel;

namespace ATRIA.Infrastructure.Services.Export;

// Kişiler listesinin kurumsal biçimli Excel dosyası. Ortak görünüm (logo, başlık, renkler, yazdırma) ExcelLayout'ta.
public class PeopleExcelExporter : IPeopleExcelExporter
{
    private const int ExpiryWarningDays = 30;

    private static readonly ExcelColumn[] Columns =
    [
        new("Ad Soyad", 24),
        new("E-posta", 32),
        new("Cep telefonu", 18),
        new("Ünvan", 26),
        new("Departman", 16),
        new("Rol", 22),
        new("Hesap", 20),
        new("İşe başlama", 13),
        new("Çalışma şekli", 14),
        new("Sözleşme", 16),
        new("Sözleşme bitişi", 15),
        new("Yıllık izin (gün)", 12),
        new("Zorunlu belgeler", 13),
        new("Sağlık raporu bitişi", 15),
        new("Son giriş", 18)
    ];

    public byte[] Export(PeopleExcelReport report)
    {
        using var workbook = new XLWorkbook();
        workbook.Properties.Author = "Atria";
        workbook.Properties.Title = $"{report.CompanyName} · Kişiler";

        IXLWorksheet sheet = ExcelLayout.AddSheet(workbook, "Kişiler");

        string subtitle = $"Oluşturulma: {report.GeneratedAt:dd.MM.yyyy HH:mm} · {report.FilterDescription}";
        ExcelLayout.WriteTitle(sheet, $"{report.CompanyName} · Kişiler", subtitle, report.CompanyLogo);
        ExcelLayout.WriteHeader(sheet, Columns);
        int lastRow = WriteRows(sheet, report.Rows);
        ExcelLayout.WriteTotal(sheet, lastRow + 2, $"Toplam: {report.Rows.Count} kişi");
        ExcelLayout.FinishSheet(sheet, lastRow, Columns.Length);

        return ExcelLayout.Save(workbook);
    }

    // Dönüş: son veri satırının numarası
    private static int WriteRows(IXLWorksheet sheet, IReadOnlyList<PersonExportRow> rows)
    {
        DateOnly today = AppTimeZone.TodayInTurkey();
        int requiredCount = Domain.Constants.DocumentTypeRules.RequiredTypes.Count();
        int row = ExcelLayout.FirstDataRow;

        foreach (PersonExportRow person in rows)
        {
            sheet.Cell(row, 1).Value = $"{person.FirstName} {person.LastName}";
            sheet.Cell(row, 2).Value = person.Email ?? string.Empty;
            sheet.Cell(row, 3).Value = FormatPhone(person.PhoneNumber);
            sheet.Cell(row, 4).Value = person.Title;
            sheet.Cell(row, 5).Value = person.DepartmentName ?? string.Empty;
            sheet.Cell(row, 6).Value = DisplayNames.ForRole(person.Role);
            sheet.Cell(row, 7).Value = DisplayNames.ForAccountStatus(person.Status);
            ExcelLayout.SetDate(sheet.Cell(row, 8), person.StartDate);
            sheet.Cell(row, 9).Value = DisplayNames.ForWorkType(person.WorkType);
            sheet.Cell(row, 10).Value = DisplayNames.ForContractType(person.ContractType);
            ExcelLayout.SetDate(sheet.Cell(row, 11), person.ContractEndDate);

            // Yıllık izin SAYI olarak yazılır: Excel'de toplanabilir, sıralanabilir
            if (person.AnnualLeaveDays is not null)
            {
                sheet.Cell(row, 12).Value = person.AnnualLeaveDays.Value;
            }
            sheet.Cell(row, 12).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            // Zorunlu belgeler: "6 / 6". Eksikse turuncu.
            IXLCell documents = sheet.Cell(row, 13);
            documents.Value = $"{person.UploadedRequiredDocumentCount} / {requiredCount}";
            documents.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            if (person.UploadedRequiredDocumentCount < requiredCount)
            {
                documents.Style.Font.FontColor = ExcelLayout.Warning;
            }

            // Sağlık raporu: 30 gün içinde bitiyorsa turuncu, bittiyse kırmızı
            IXLCell healthReport = sheet.Cell(row, 14);
            ExcelLayout.SetDate(healthReport, person.HealthReportExpiresOn);
            if (person.HealthReportExpiresOn is not null)
            {
                int daysLeft = person.HealthReportExpiresOn.Value.DayNumber - today.DayNumber;
                if (daysLeft < 0)
                {
                    healthReport.Style.Font.FontColor = ExcelLayout.Danger;
                    healthReport.Style.Font.Bold = true;
                }
                else if (daysLeft <= ExpiryWarningDays)
                {
                    healthReport.Style.Font.FontColor = ExcelLayout.Warning;
                }
            }

            // Son giriş: Türkiye saatiyle; hiç girmediyse açıklama
            IXLCell lastLogin = sheet.Cell(row, 15);
            if (person.LastLoginAt is not null)
            {
                ExcelLayout.SetDateTime(lastLogin, AppTimeZone.ToTurkeyTime(person.LastLoginAt.Value));
            }
            else
            {
                lastLogin.Value = "Henüz giriş yapmadı";
                lastLogin.Style.Font.FontColor = ExcelLayout.Muted;
            }

            IXLRange line = ExcelLayout.StyleDataRow(sheet, row, Columns.Length);

            // Kapalı hesap: bütün satır gri
            if (person.Status == AccountStatus.Closed)
            {
                line.Style.Font.FontColor = ExcelLayout.Muted;
            }

            row++;
        }

        return row - 1;
    }

    // "+905321234567" -> "+90 532 123 45 67"
    private static string FormatPhone(string? phone)
    {
        if (phone is null || phone.Length != 13 || !phone.StartsWith("+90"))
        {
            return phone ?? string.Empty;
        }

        return $"+90 {phone[3..6]} {phone[6..9]} {phone[9..11]} {phone[11..13]}";
    }
}