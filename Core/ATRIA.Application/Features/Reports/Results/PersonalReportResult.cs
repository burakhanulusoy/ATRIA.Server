using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Reports.Results;

// Kişinin dönem raporu (Raporum; 4. adımda yöneticinin kişi raporu). Süreler saniye, anlar UTC, tarihler Türkiye takvimi.
// Sadece mesai saatleri ve çalışma günleri sayılır; öğle arası düşülmüştür.
public class PersonalReportResult
{
    public Guid UserId { get; set; }
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }                   // Bugünden sonrası bugüne kırpılır
    public bool IncludesToday { get; set; }            // Bugünün rakamları anlık (gün sürüyor)

    // "Mesai saatleri içinde, 09:00 – 18:00" yazısı için şirketin bugünkü ayarı
    public TimeOnly WorkStartTime { get; set; }
    public TimeOnly WorkEndTime { get; set; }
    public TimeOnly? LunchStartTime { get; set; }
    public TimeOnly? LunchEndTime { get; set; }

    public ReportTotalsResult Totals { get; set; } = new();
    public ReportPreviousPeriodResult Previous { get; set; } = new();   // Aynı uzunlukta bir önceki dönem

    public int MeetingCount { get; set; }                               // Katıldığı ve mesai içinde süren toplantılar
    public List<ReportMeetingResult> Meetings { get; set; } = [];       // Aynı toplantılar, yeniden eskiye
    public int CallCount { get; set; }                                  // Açılmış ve mesai içinde süren görüşmeler

    public ReportLeaveDaysResult LeaveDays { get; set; } = new();       // Dönemdeki onaylı izin günleri (iş günleri)
    public ReportTasksResult Tasks { get; set; } = new();

    public List<ReportDayResult> Days { get; set; } = [];               // Dönemin her günü (grafik ve tablo)
}

public class ReportTotalsResult
{

    // long: şirket raporu bütün kişileri birlikte toplar; 500 kişinin bir yılı int'e sığmaz (3 milyar saniyeden fazla)
    public long PlannedWorkSeconds { get; set; }
    public long OnlineSeconds { get; set; }     // Aktif + uzakta
    public long ActiveSeconds { get; set; }     // Toplantı ve görüşme dahil
    public long AwaySeconds { get; set; }
    public long MeetingSeconds { get; set; }
    public long CallSeconds { get; set; }

    // Çalışılması gereken gün sayısı: tam iş günü 1, arife ya da yarım gün izin 0,5 (kayıt yok günleri hariç)
    public decimal ExpectedWorkDays { get; set; }

    // Günde ortalama: tamamlanmış günler üzerinden (bugün sürdüğü için girmez). Hesaplanacak gün yoksa boş.
    public int? AverageOnlineSeconds { get; set; }
    public int? AverageActiveSeconds { get; set; }
    public int? AverageAwaySeconds { get; set; }
}

public class ReportPreviousPeriodResult
{
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    public bool HasData { get; set; }          // false → "Geçen hafta" satırı gösterilmez (hepsi kayıt yok)
    public int OnlineSeconds { get; set; }
    public int ActiveSeconds { get; set; }
    public int AwaySeconds { get; set; }
}

public class ReportMeetingResult
{
    public Guid MeetingId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime JoinedAt { get; set; }     // Kişinin ilk katılışı
    public int Seconds { get; set; }          // Kişinin toplantıda kaldığı süre (ilk katılıştan son ayrılışa)
}

// Türlere göre dağılım yöneticinin kişi raporunda gizli (KVKK): Annual, Excuse, Sick null; sadece Total dolu.
public class ReportLeaveDaysResult
{
    public decimal? Annual { get; set; } = 0m;
    public decimal? Excuse { get; set; } = 0m;
    public decimal? Sick { get; set; } = 0m;
    public decimal Total { get; set; }
}

public class ReportTasksResult
{
    // Tasarımdaki cümle: "Bu dönem N görevden M'si tamamlandı. Kalan: ..." (bitiş tarihi dönemde olanlar)
    public int DueTotal { get; set; }
    public int DueCompleted { get; set; }
    public List<ReportTaskItemResult> DueRemaining { get; set; } = [];

    // Dönemde tamamlananlar (tamamlanma anı dönemde) ve zamanında / geç
    public int CompletedInPeriod { get; set; }
    public int CompletedOnTime { get; set; }
    public int CompletedLate { get; set; }

    // Bugünün durumu (dönemden bağımsız)
    public int OpenNow { get; set; }           // Yapılacak + onay bekleyen + geciken
    public int OverdueNow { get; set; }
}

public class ReportTaskItemResult
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateOnly DueDate { get; set; }
    public WorkTaskStatus Status { get; set; }   // ToDo ya da AwaitingApproval
    public bool IsOverdue { get; set; }
}

public class ReportDayResult
{
    public DateOnly Date { get; set; }
    public ReportDayKind Kind { get; set; }
    public bool IsToday { get; set; }          // Rakamlar anlık, gün sürüyor
    public string? HolidayName { get; set; }
    public LeaveType? LeaveType { get; set; }  // İzinli ya da yarım gün izinliyse

    public int PlannedWorkSeconds { get; set; }
    public int OnlineSeconds { get; set; }
    public int ActiveSeconds { get; set; }
    public int AwaySeconds { get; set; }
    public int MeetingSeconds { get; set; }
    public int CallSeconds { get; set; }
    public DateTime? FirstOnlineAt { get; set; }
    public DateTime? LastOnlineAt { get; set; }
}