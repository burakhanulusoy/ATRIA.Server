using ATRIA.Application.Contracts.Infrastructure;
using ClosedXML.Excel;

namespace ATRIA.Infrastructure.Services.Export;

// Toplantı tablosunun Excel dosyası, iki sayfa (proje notu): "Görevler" (görev başına satır) ve "Toplantılar" (toplantı başına satır).
// Ortak görünüm ExcelLayout'ta. Satırlar ekrana hazır gelir (Türkiye saati, Türkçe durum); burası sadece biçimler.
public class MeetingHistoryExcelExporter : IMeetingHistoryExcelExporter
{
    private static readonly ExcelColumn[] TaskColumns =
    [
        new("Toplantı tarihi", 17),
        new("Toplantı", 30),
        new("Görev", 40),
        new("Kimde", 22),
        new("Departman", 16),
        new("Bitiş", 12),
        new("Durum", 15),
        new("Yapıldığı gün", 13),
        new("Geç yapıldı", 11)
    ];

    private static readonly ExcelColumn[] MeetingColumns =
    [
        new("Tarih", 17),
        new("Toplantı", 34),
        new("Tür", 20),
        new("Departman", 16),
        new("Açan", 22),
        new("Katılımcı", 11),
        new("Süre (dk)", 11),
        new("Görev", 9)
    ];

    public byte[] Export(MeetingHistoryExcelReport report)
    {
        using var workbook = new XLWorkbook();
        workbook.Properties.Author = "Atria";
        workbook.Properties.Title = $"{report.CompanyName} · Toplantılar";

        string subtitle = $"Oluşturulma: {report.GeneratedAt:dd.MM.yyyy HH:mm} · {report.FilterDescription}";

        // Sayfa sırası proje notundaki gibi: önce Görevler, sonra Toplantılar
        IXLWorksheet taskSheet = ExcelLayout.AddSheet(workbook, "Görevler");
        ExcelLayout.WriteTitle(taskSheet, $"{report.CompanyName} · Toplantı görevleri", subtitle, report.CompanyLogo);
        ExcelLayout.WriteHeader(taskSheet, TaskColumns);
        int lastTaskRow = WriteTaskRows(taskSheet, report.Tasks);
        ExcelLayout.WriteTotal(taskSheet, lastTaskRow + 2, $"Toplam: {report.Tasks.Count} görev");
        ExcelLayout.FinishSheet(taskSheet, lastTaskRow, TaskColumns.Length);

        IXLWorksheet meetingSheet = ExcelLayout.AddSheet(workbook, "Toplantılar");
        ExcelLayout.WriteTitle(meetingSheet, $"{report.CompanyName} · Toplantılar", subtitle, report.CompanyLogo);
        ExcelLayout.WriteHeader(meetingSheet, MeetingColumns);
        int lastMeetingRow = WriteMeetingRows(meetingSheet, report.Meetings);
        ExcelLayout.WriteTotal(meetingSheet, lastMeetingRow + 2, $"Toplam: {report.Meetings.Count} toplantı");
        ExcelLayout.FinishSheet(meetingSheet, lastMeetingRow, MeetingColumns.Length);

        return ExcelLayout.Save(workbook);
    }

    // Dönüş: son veri satırının numarası
    private static int WriteTaskRows(IXLWorksheet sheet, IReadOnlyList<MeetingTaskExcelRow> tasks)
    {
        int row = ExcelLayout.FirstDataRow;
        foreach (MeetingTaskExcelRow task in tasks)
        {
            ExcelLayout.SetDateTime(sheet.Cell(row, 1), task.MeetingStartedAt);
            sheet.Cell(row, 2).Value = task.MeetingTitle;
            sheet.Cell(row, 3).Value = task.Title;
            sheet.Cell(row, 4).Value = task.AssigneeName;
            sheet.Cell(row, 5).Value = task.DepartmentName ?? string.Empty;
            ExcelLayout.SetDate(sheet.Cell(row, 6), task.DueDate);

            // Gecikti: kırmızı ve kalın
            IXLCell status = sheet.Cell(row, 7);
            status.Value = task.StatusName;
            if (task.IsOverdue)
            {
                status.Style.Font.FontColor = ExcelLayout.Danger;
                status.Style.Font.Bold = true;
            }

            ExcelLayout.SetDate(sheet.Cell(row, 8), task.CompletedOn);

            // Geç yapıldı: "Evet" turuncu (bitişten sonra "Yaptım" dedi)
            IXLCell late = sheet.Cell(row, 9);
            late.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            if (task.CompletedLate)
            {
                late.Value = "Evet";
                late.Style.Font.FontColor = ExcelLayout.Warning;
            }

            // Uzun görev başlıkları kaydırılır; satır yüksekliği içeriğe göre
            sheet.Cell(row, 2).Style.Alignment.WrapText = true;
            sheet.Cell(row, 3).Style.Alignment.WrapText = true;
            ExcelLayout.StyleDataRow(sheet, row, TaskColumns.Length, height: null);

            row++;
        }

        return row - 1;
    }

    private static int WriteMeetingRows(IXLWorksheet sheet, IReadOnlyList<MeetingExcelRow> meetings)
    {
        int row = ExcelLayout.FirstDataRow;
        foreach (MeetingExcelRow meeting in meetings)
        {
            ExcelLayout.SetDateTime(sheet.Cell(row, 1), meeting.StartedAt);
            sheet.Cell(row, 2).Value = meeting.Title;
            sheet.Cell(row, 3).Value = meeting.TypeName;
            sheet.Cell(row, 4).Value = meeting.DepartmentName ?? string.Empty;
            sheet.Cell(row, 5).Value = meeting.CreatedByName;
            ExcelLayout.SetNumber(sheet.Cell(row, 6), meeting.AttendeeCount);
            ExcelLayout.SetNumber(sheet.Cell(row, 7), meeting.DurationMinutes);
            ExcelLayout.SetNumber(sheet.Cell(row, 8), meeting.TaskCount);

            sheet.Cell(row, 2).Style.Alignment.WrapText = true;
            ExcelLayout.StyleDataRow(sheet, row, MeetingColumns.Length, height: null);

            row++;
        }

        return row - 1;
    }
}