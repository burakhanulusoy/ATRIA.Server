using ATRIA.Application.Contracts.Infrastructure;
using ClosedXML.Excel;

namespace ATRIA.Infrastructure.Services.Export;

// Şirket raporunun kişi bazında Excel'i, iki sayfa: "Kişiler" (kişi başına dönem toplamları) ve "Günlük döküm" (kişi x gün).
// Kararlar: proje notları, "Şirket raporu PDF ve Excel kararları (16 Aralık 2026, 4c)". Ortak görünüm ExcelLayout'ta.
// Süreler gerçek süre değeri ([s]:dd): Excel'de toplanabilir ve ortalaması alınabilir. En altta toplam satırı formülle.
public class CompanyReportExcelExporter : ICompanyReportExcelExporter
{
    private static readonly ExcelColumn[] PeopleColumns =
    [
        new("Ad Soyad", 26),
        new("Departman", 16),
        new("Ünvan", 22),
        new("Çalışılması gereken gün", 12),
        new("Planlanan mesai", 11),
        new("Çevrimiçi", 11),
        new("Aktif (toplantı ve görüşme dahil)", 13),
        new("Toplantıda", 11),
        new("Görüşmede", 11),
        new("Uzakta", 10),
        new("Günlük ortalama aktif", 12),
        new("Toplantı sayısı", 10),
        new("Görüşme sayısı", 10),
        new("İzin günü", 9),
        new("Tamamlanan görev", 11),
        new("Zamanında", 10),
        new("Geç", 8),
        new("Şu an geciken", 10)
    ];

    private static readonly ExcelColumn[] DayColumns =
    [
        new("Tarih", 12),
        new("Ad Soyad", 26),
        new("Departman", 16),
        new("Gün", 18),
        new("Planlanan mesai", 11),
        new("Çevrimiçi", 11),
        new("Aktif (toplantı ve görüşme dahil)", 13),
        new("Toplantıda", 11),
        new("Görüşmede", 11),
        new("Uzakta", 10),
        new("İlk çevrimiçi", 10),
        new("Son çevrimiçi", 10)
    ];

    // Toplam satırında formülle toplanan sütunlar (1'den başlayan sütun numarası) ve biçimleri
    private static readonly int[] PeopleDurationColumns = [5, 6, 7, 8, 9, 10];
    private static readonly int[] PeopleNumberColumns = [12, 13, 15, 16, 17, 18];
    private static readonly int[] PeopleDecimalColumns = [4, 14];
    private static readonly int[] DayDurationColumns = [5, 6, 7, 8, 9, 10];

    public byte[] Export(CompanyReportExcelDocument document)
    {
        using var workbook = new XLWorkbook();
        workbook.Properties.Author = "Atria";
        workbook.Properties.Title = $"{document.CompanyName} · Şirket raporu";

        string title = $"{document.CompanyName} · Şirket raporu";
        string subtitle = $"{document.ScopeName} · {document.From:dd.MM.yyyy} – {document.To:dd.MM.yyyy} · "
                          + $"Hazırlayan: {document.PreparedBy}, {document.GeneratedAt:dd.MM.yyyy HH:mm}";

        IXLWorksheet peopleSheet = ExcelLayout.AddSheet(workbook, "Kişiler");
        ExcelLayout.WriteTitle(peopleSheet, title, subtitle, document.CompanyLogo);
        ExcelLayout.WriteHeader(peopleSheet, PeopleColumns);
        int lastPeopleRow = WritePeopleRows(peopleSheet, document.People);
        WritePeopleTotal(peopleSheet, lastPeopleRow, document.People.Count);
        ExcelLayout.FinishSheet(peopleSheet, lastPeopleRow, PeopleColumns.Length);

        IXLWorksheet daySheet = ExcelLayout.AddSheet(workbook, "Günlük döküm");
        ExcelLayout.WriteTitle(daySheet, $"{document.CompanyName} · Günlük döküm", subtitle, document.CompanyLogo);
        ExcelLayout.WriteHeader(daySheet, DayColumns);
        int lastDayRow = WriteDayRows(daySheet, document.Days);
        WriteDayTotal(daySheet, lastDayRow, document.Days.Count);
        ExcelLayout.FinishSheet(daySheet, lastDayRow, DayColumns.Length);

        return ExcelLayout.Save(workbook);
    }

    // Dönüş: son veri satırının numarası
    private static int WritePeopleRows(IXLWorksheet sheet, IReadOnlyList<CompanyReportPersonExcelRow> people)
    {
        int row = ExcelLayout.FirstDataRow;
        foreach (CompanyReportPersonExcelRow person in people)
        {
            sheet.Cell(row, 1).Value = person.IsClosed ? $"{person.FullName} (Ayrıldı)" : person.FullName;
            sheet.Cell(row, 2).Value = person.DepartmentName ?? string.Empty;
            sheet.Cell(row, 3).Value = person.Title;
            ExcelLayout.SetDecimal(sheet.Cell(row, 4), person.ExpectedWorkDays);
            ExcelLayout.SetDuration(sheet.Cell(row, 5), person.PlannedSeconds);
            ExcelLayout.SetDuration(sheet.Cell(row, 6), person.OnlineSeconds);
            ExcelLayout.SetDuration(sheet.Cell(row, 7), person.ActiveSeconds);
            ExcelLayout.SetDuration(sheet.Cell(row, 8), person.MeetingSeconds);
            ExcelLayout.SetDuration(sheet.Cell(row, 9), person.CallSeconds);
            ExcelLayout.SetDuration(sheet.Cell(row, 10), person.AwaySeconds);
            ExcelLayout.SetDuration(sheet.Cell(row, 11), person.AverageActiveSeconds);
            ExcelLayout.SetNumber(sheet.Cell(row, 12), person.MeetingCount);
            ExcelLayout.SetNumber(sheet.Cell(row, 13), person.CallCount);
            ExcelLayout.SetDecimal(sheet.Cell(row, 14), person.LeaveDays);
            ExcelLayout.SetNumber(sheet.Cell(row, 15), person.TasksCompleted);
            ExcelLayout.SetNumber(sheet.Cell(row, 16), person.TasksCompletedOnTime);
            ExcelLayout.SetNumber(sheet.Cell(row, 17), person.TasksCompletedLate);
            ExcelLayout.SetNumber(sheet.Cell(row, 18), person.TasksOverdueNow);

            IXLRange line = ExcelLayout.StyleDataRow(sheet, row, PeopleColumns.Length);

            // Ayrılan kişi: satır gri
            if (person.IsClosed)
            {
                line.Style.Font.FontColor = ExcelLayout.Muted;
            }

            // Geciken görev varsa kırmızı ve kalın
            if (person.TasksOverdueNow > 0)
            {
                sheet.Cell(row, 18).Style.Font.FontColor = ExcelLayout.Danger;
                sheet.Cell(row, 18).Style.Font.Bold = true;
            }

            row++;
        }

        return row - 1;
    }

    private static int WriteDayRows(IXLWorksheet sheet, IReadOnlyList<CompanyReportDayExcelRow> days)
    {
        int row = ExcelLayout.FirstDataRow;
        foreach (CompanyReportDayExcelRow day in days)
        {
            ExcelLayout.SetDate(sheet.Cell(row, 1), day.Date);
            sheet.Cell(row, 2).Value = day.FullName;
            sheet.Cell(row, 3).Value = day.DepartmentName ?? string.Empty;
            sheet.Cell(row, 4).Value = day.DayKindName;
            ExcelLayout.SetDuration(sheet.Cell(row, 5), day.PlannedSeconds);
            ExcelLayout.SetDuration(sheet.Cell(row, 6), day.OnlineSeconds);
            ExcelLayout.SetDuration(sheet.Cell(row, 7), day.ActiveSeconds);
            ExcelLayout.SetDuration(sheet.Cell(row, 8), day.MeetingSeconds);
            ExcelLayout.SetDuration(sheet.Cell(row, 9), day.CallSeconds);
            ExcelLayout.SetDuration(sheet.Cell(row, 10), day.AwaySeconds);
            ExcelLayout.SetTime(sheet.Cell(row, 11), day.FirstOnlineAt);
            ExcelLayout.SetTime(sheet.Cell(row, 12), day.LastOnlineAt);

            ExcelLayout.StyleDataRow(sheet, row, DayColumns.Length);
            row++;
        }

        return row - 1;
    }

    // En alt: "Toplam: 16 kişi" ve sütun toplamları (SUM formülü; dosyada satır silinirse kendiliğinden güncellenir)
    private static void WritePeopleTotal(IXLWorksheet sheet, int lastRow, int count)
    {
        int totalRow = lastRow + 2;
        ExcelLayout.WriteTotal(sheet, totalRow, $"Toplam: {count} kişi");
        if (count == 0)
        {
            return;
        }

        WriteSums(sheet, totalRow, lastRow, PeopleDurationColumns, "[h]:mm");
        WriteSums(sheet, totalRow, lastRow, PeopleNumberColumns, "0");
        WriteSums(sheet, totalRow, lastRow, PeopleDecimalColumns, "General");
    }

    private static void WriteDayTotal(IXLWorksheet sheet, int lastRow, int count)
    {
        int totalRow = lastRow + 2;
        ExcelLayout.WriteTotal(sheet, totalRow, $"Toplam: {count} satır");
        if (count == 0)
        {
            return;
        }

        WriteSums(sheet, totalRow, lastRow, DayDurationColumns, "[h]:mm");
    }

    private static void WriteSums(IXLWorksheet sheet, int totalRow, int lastRow, int[] columns, string format)
    {
        foreach (int column in columns)
        {
            IXLCell cell = sheet.Cell(totalRow, column);
            string letter = XLHelper.GetColumnLetterFromNumber(column);
            cell.FormulaA1 = $"SUM({letter}{ExcelLayout.FirstDataRow}:{letter}{lastRow})";
            cell.Style.NumberFormat.Format = format;
            cell.Style.Font.Bold = true;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }
    }
}