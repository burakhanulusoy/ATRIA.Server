using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Reports.Results;

// Bugünün akışı. Zamanlar UTC (Angular yerel saate çevirir), mesai saatleri Türkiye saati.
public class TodayActivityResult
{
    public DateOnly Date { get; set; }

    // false → bugün sayılmıyor; DayOffReason sebebi (hafta sonu, tatil, izinli). Dilimler boş.
    public bool IsWorkDay { get; set; }
    public ReportDayOffReason? DayOffReason { get; set; }
    public string? HolidayName { get; set; }          // Tatil ya da arife adı ("Ramazan Bayramı Arifesi")

    // Bugünkü mesai (arife ve yarım gün izin düşülmüş). Çalışma günü değilse boş.
    public TimeOnly? WorkStart { get; set; }
    public TimeOnly? WorkEnd { get; set; }
    public TimeOnly? LunchStart { get; set; }     // Öğle arası (mesaiyle kesişen kısmı; yoksa boş)
    public TimeOnly? LunchEnd { get; set; }
    public int PlannedWorkSeconds { get; set; }   // Öğle arası düşülmüş

    // Mesai başından şu ana kadar (mesai bittiyse sonuna kadar). Mesai başlamadıysa boş.
    public List<ActivitySegmentResult> Segments { get; set; } = [];
    public ActivityTotalsResult Totals { get; set; } = new();
}

public class ActivitySegmentResult
{
    public ActivityTimelineState State { get; set; }   // JSON'da metin: Active, Away, InMeeting, InCall, Offline, LunchBreak
    public string? Label { get; set; }                 // Toplantıda: toplantının adı; Görüşmede: görüşülen kişinin adı
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public int Seconds { get; set; }
}

public class ActivityTotalsResult
{
    public int OnlineSeconds { get; set; }    // Ana ölçü: aktif + uzakta
    public int ActiveSeconds { get; set; }    // Toplantı ve görüşme dahil
    public int AwaySeconds { get; set; }
    public int MeetingSeconds { get; set; }
    public int CallSeconds { get; set; }
    public DateTime? FirstOnlineAt { get; set; }
}