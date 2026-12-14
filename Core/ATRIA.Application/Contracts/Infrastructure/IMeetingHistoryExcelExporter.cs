namespace ATRIA.Application.Contracts.Infrastructure;

// Toplantı tablosunu iki sayfalı Excel dosyasına çevirir: "Görevler" ve "Toplantılar". Dosya biçimi Infrastructure'ın işi (ClosedXML).
public interface IMeetingHistoryExcelExporter
{
    byte[] Export(MeetingHistoryExcelReport report);
}

// Dosyaya girecek her şey, ekrana hazır hâlde (saatler Türkiye saati, durumlar Türkçe).
// CompanyLogo: PNG/JPG içeriği; yoksa null (başlık logosuz yazılır).
public record MeetingHistoryExcelReport(
    string CompanyName,
    string FilterDescription,
    DateTime GeneratedAt,
    IReadOnlyList<MeetingExcelRow> Meetings,
    IReadOnlyList<MeetingTaskExcelRow> Tasks,
    byte[]? CompanyLogo);

// "Toplantılar" sayfasının bir satırı
public record MeetingExcelRow(
    DateTime StartedAt,             // Türkiye saati
    string Title,
    string TypeName,
    string? DepartmentName,
    string CreatedByName,
    int AttendeeCount,
    int DurationMinutes,
    int TaskCount);

// "Görevler" sayfasının bir satırı (sadece kişiye düşmüş görevler)
public record MeetingTaskExcelRow(
    DateTime MeetingStartedAt,      // Türkiye saati
    string MeetingTitle,
    string Title,
    string AssigneeName,
    string? DepartmentName,
    DateOnly DueDate,
    string StatusName,              // Yapılacak / Onay bekliyor / Yapıldı / Gecikti
    bool IsOverdue,
    DateOnly? CompletedOn,          // "Yaptım" dediği gün (Türkiye)
    bool CompletedLate);