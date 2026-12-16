using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Reports.Results;

// Şirket raporu (onaylı tasarım "Şirket raporu"). Süreler saniye, anlar UTC, tarihler Türkiye takvimi.
// Kararlar: proje notları, "Şirket raporu kararları (16 Aralık 2026, 4. adım)".
public class CompanyReportResult
{
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }                     // Bugünden sonrası bugüne kırpılır
    public bool IncludesToday { get; set; }

    public TimeOnly WorkStartTime { get; set; }
    public TimeOnly WorkEndTime { get; set; }
    public TimeOnly? LunchStartTime { get; set; }
    public TimeOnly? LunchEndTime { get; set; }

    // Departman süzgeci: müdür seçebilir (boş = bütün şirket); departman yöneticisinde kendi departmanına kilitli
    public Guid? DepartmentId { get; set; }
    public bool CanChooseDepartment { get; set; }
    public List<ReportDepartmentOptionResult> DepartmentOptions { get; set; } = [];

    public int PeopleCount { get; set; }                 // "3 departman, 16 kişi"
    public int DepartmentCount { get; set; }

    public CompanyReportCardsResult Cards { get; set; } = new();
    public List<DepartmentComparisonResult> Departments { get; set; } = [];
    public OfficeNowResult OfficeNow { get; set; } = new();
    public PendingLeavesResult PendingLeaves { get; set; } = new();
    public OccupancyResult Occupancy { get; set; } = new();
    public MeetingCapacityResult? Capacity { get; set; }  // Sadece müdür (kapasiteyi o değiştirir)
}

public class ReportDepartmentOptionResult
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class CompanyReportCardsResult
{
    // Kişi başına, günde (tamamlanmış iş günleri; izin, tatil ve kayıt yok günleri hariç). Gün yoksa boş.
    public int? AverageActiveSeconds { get; set; }
    public int? AverageOnlineSeconds { get; set; }
    public int? AverageAwaySeconds { get; set; }

    // Dönemde mesai içinde yapılan ve kapsamdan en az bir kişinin katıldığı toplantılar; süre toplantının kendi süresi
    public int MeetingCount { get; set; }
    public int MeetingSeconds { get; set; }

    public List<string> OnLeaveToday { get; set; } = [];   // Bugün izinli olanların adları (sayı = Count); izin türü yok
    public decimal LeaveDays { get; set; }                 // Dönemin onaylı izin günleri (iş günleri, ileri tarihliler dahil)
}

// Departman karşılaştırması: kişi başına günlük ortalamalar (grafik üst üste: Aktif, Toplantıda, Görüşmede, Uzakta)
public class DepartmentComparisonResult
{
    public Guid DepartmentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ManagerName { get; set; }
    public int PeopleCount { get; set; }

    public int? AverageOnlineSeconds { get; set; }       // Tablodaki "Günlük süre"
    public int? AverageActiveSeconds { get; set; }       // Toplantı ve görüşme dahil
    public int? AveragePureActiveSeconds { get; set; }   // Grafikteki "Aktif" katmanı (toplantı ve görüşme hariç)
    public int? AverageMeetingSeconds { get; set; }
    public int? AverageCallSeconds { get; set; }
    public int? AverageAwaySeconds { get; set; }

    public int MeetingCount { get; set; }
    public decimal LeaveDays { get; set; }
}

// "Şu an ofiste": canlı durum sayıları (ofis ekranıyla aynı kural)
public class OfficeNowResult
{
    public int PeopleCount { get; set; }
    public List<PresenceCountResult> Counts { get; set; } = [];
}

public class PresenceCountResult
{
    public PresenceStatus Status { get; set; }
    public int Count { get; set; }
}

public class PendingLeavesResult
{
    public int Total { get; set; }
    public int AtHumanResources { get; set; }
    public int AtManagers { get; set; }
}

// "Ofis doluluğu": son 4 hafta (dünden geriye 28 gün), gün x saat, çevrimiçi oranı
public class OccupancyResult
{
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    public List<OccupancyCellResult> Cells { get; set; } = [];
    public OccupancyCellResult? Busiest { get; set; }
    public OccupancyCellResult? Emptiest { get; set; }
}

public class OccupancyCellResult
{
    public DayOfWeek DayOfWeek { get; set; }
    public int Hour { get; set; }                        // 11 = 11:00-12:00
    public decimal Ratio { get; set; }                   // 0-1: çevrimiçi dakika / çalışması gereken dakika
    public decimal AverageOnlinePeople { get; set; }     // "Ortalama 15 / 16 kişi çevrimiçi"
    public decimal AverageExpectedPeople { get; set; }
}

public class MeetingCapacityResult
{
    public int Capacity { get; set; }                    // Şirketin varsayılan toplantı kapasitesi
    public int LargestMeetingAttended { get; set; }      // Dönemin en kalabalık toplantısı (gerçekten katılan)
    public string? LargestMeetingTitle { get; set; }
    public int MeetingsAtCapacity { get; set; }          // Katılan sayısı kendi sınırına dayanan toplantılar
}