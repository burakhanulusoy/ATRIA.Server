namespace ATRIA.Application.Contracts.Infrastructure;

// Şirket raporunun kişi bazında Excel'i, iki sayfa: "Kişiler" (kişi başına dönem toplamları) ve "Günlük döküm"
// (kişi x gün). Kararlar: proje notları, "Şirket raporu PDF ve Excel kararları (16 Aralık 2026, 4c)".
public interface ICompanyReportExcelExporter
{
    byte[] Export(CompanyReportExcelDocument document);
}

// Dosyaya girecek her şey, ekrana hazır hâlde (saatler Türkiye saati, gün türleri Türkçe). Süreler saniye.
// ScopeName: "Tüm şirket" ya da departman adı. CompanyLogo: PNG/JPG; yoksa null.
public record CompanyReportExcelDocument(
    string CompanyName,
    byte[]? CompanyLogo,
    DateTime GeneratedAt,
    string PreparedBy,
    string ScopeName,
    DateOnly From,
    DateOnly To,
    IReadOnlyList<CompanyReportPersonExcelRow> People,
    IReadOnlyList<CompanyReportDayExcelRow> Days);

// "Kişiler" sayfasının bir satırı. İzin günü sadece toplam (türler gizli, KVKK).
public record CompanyReportPersonExcelRow(
    string FullName,
    string? DepartmentName,
    string Title,
    bool IsClosed,                 // Kapatılmış hesap: "Ayrıldı" işareti (sadece müdürün dosyasında)
    decimal ExpectedWorkDays,
    long PlannedSeconds,
    long OnlineSeconds,
    long ActiveSeconds,            // Toplantı ve görüşme dahil
    long MeetingSeconds,
    long CallSeconds,
    long AwaySeconds,
    int? AverageActiveSeconds,     // Günlük ortalama (tamamlanmış günler); gün yoksa boş
    int MeetingCount,
    int CallCount,
    decimal LeaveDays,
    int TasksCompleted,            // Dönemde tamamlanan
    int TasksCompletedOnTime,
    int TasksCompletedLate,
    int TasksOverdueNow);          // Bugün itibarıyla geciken

// "Günlük döküm" sayfasının bir satırı: sadece rakamı olan günler (iş günü, arife, yarım gün izin)
public record CompanyReportDayExcelRow(
    string FullName,
    string? DepartmentName,
    DateOnly Date,
    string DayKindName,            // "İş günü", "Arife", "Yarım gün izin"; bugünse sonuna "(sürüyor)"
    int PlannedSeconds,
    int OnlineSeconds,
    int ActiveSeconds,
    int MeetingSeconds,
    int CallSeconds,
    int AwaySeconds,
    TimeOnly? FirstOnlineAt,       // Türkiye saati
    TimeOnly? LastOnlineAt);