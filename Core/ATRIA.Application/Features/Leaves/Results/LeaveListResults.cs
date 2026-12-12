using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Leaves.Results;

// ======================= İZİNLERİM: SAĞ PANEL =======================
// Her grupta en fazla 3 kart; TotalCount - Items.Count = "+N talep daha"
public class LeaveSummaryResult
{
    public LeaveSummaryGroup Pending { get; set; } = new();            // Bütün bekleyenler
    public LeaveSummaryGroup Upcoming { get; set; } = new();           // Bugün süren ve önümüzdeki onaylı izinler
    public LeaveSummaryGroup RecentlyRejected { get; set; } = new();   // Son 30 günde reddedilenler
}

public class LeaveSummaryGroup
{
    public List<LeaveRequestResult> Items { get; set; } = [];
    public int TotalCount { get; set; }
}

// ======================= İZİNLERİM: TAKVİM =======================
public class MyLeaveCalendarResult
{
    public List<LeaveRequestResult> MyLeaves { get; set; } = [];   // Kendi bekleyen ve onaylı izinleri (yeşil / sarı çizgili)
    public List<TeamLeaveResult> TeamLeaves { get; set; } = [];    // Departmandan izinliler (pembe, isimli)
}

// KVKK: iş arkadaşının izninden sadece ad ve tarih. Tür (hastalık olabilir) ve açıklama YOK.
public record TeamLeaveResult(Guid UserId, string FullName, DateOnly StartDate, DateOnly EndDate, HalfDayPart? HalfDay);

// ======================= TALEP DETAYI =======================
public class LeaveDetailResult
{
    public LeaveRequestResult Request { get; set; } = null!;
    public LeaveEmployeeResult Employee { get; set; } = null!;
    public List<LeaveStepResult> Steps { get; set; } = [];         // Gönderildi, yönetici onayladı + notu, İK onayı... (eskiden yeniye)
    public LeaveBalanceResult Balance { get; set; } = null!;       // İK ekranındaki yıllık izin hakkı çubuğu (talebin yılı)

    // Ekrandaki düğmeler için: kural backend'de, Angular sadece gösterir/gizler
    public bool CanDecide { get; set; }     // Onayla / Reddet
    public bool CanCancel { get; set; }     // Geri çek / İptal et
    public bool CanShorten { get; set; }    // Kısalt (İK, başlamış izin)
}

public class LeaveEmployeeResult
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? DepartmentName { get; set; }
    public string? ProfilePhotoUrl { get; set; }
}

// Geçmişin bir satırı. Ad ve rol işlem ANINDAKİ haliyle (geçmiş değişmez).
public class LeaveStepResult
{
    public LeaveAction Action { get; set; }
    public string ActorName { get; set; } = string.Empty;
    public string ActorRoleName { get; set; } = string.Empty;   // Türkçe: "Departman yöneticisi"
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }                     // UTC; Angular yerel saate çevirir
}

// ======================= İZİN ONAYLARI: LİSTE =======================
// Sol listedeki satır. Detay için GET /api/leaves/{id}.
public class LeaveApprovalItemResult
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public Guid? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public string? ProfilePhotoUrl { get; set; }
    public LeaveType Type { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public HalfDayPart? HalfDay { get; set; }
    public decimal Days { get; set; }
    public string? Reason { get; set; }
    public LeaveStatus Status { get; set; }
    public bool HasDocument { get; set; }
    public DateTime CreatedAt { get; set; }
}

// ======================= İZİN ONAYLARI: TAKVİM =======================
// Satırlar kişiler, sütunlar ayın günleri, her izin bir çubuk.
public class LeaveCalendarResult
{
    public int Year { get; set; }
    public int Month { get; set; }
    public List<CalendarPersonResult> People { get; set; } = [];   // Satırlar (İK'da departmana göre gruplanır)
    public List<CalendarLeaveResult> Leaves { get; set; } = [];    // Çubuklar (UserId ile satıra bağlanır)
    public List<CalendarDayResult> Days { get; set; } = [];        // Alttaki "bu gün kaç kişi izinli" satırı
}

public class CalendarPersonResult
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? ProfilePhotoUrl { get; set; }
    public Guid? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
}

// Renk: Approved = yeşil | WaitingForMe = sarı çizgili | bekliyor ama başkasında = sarı kesikli
public class CalendarLeaveResult
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public LeaveType Type { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public HalfDayPart? HalfDay { get; set; }
    public decimal Days { get; set; }
    public LeaveStatus Status { get; set; }
    public bool WaitingForMe { get; set; }
}

// Bir günde izinli kişi sayısı (onaylı) ve onay bekleyen sayısı. Kalabalık günler Angular'da sarı/kırmızı.
public record CalendarDayResult(DateOnly Date, int ApprovedCount, int PendingCount);