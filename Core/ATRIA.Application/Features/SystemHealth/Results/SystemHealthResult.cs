using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.SystemHealth.Results;

// GET /api/admin/system-health: Sistem durumu sayfasının tamamı (onaylı OwnerSystem ve OwnerPanelStates tasarımları)
public class SystemHealthResult
{
    // Üstteki bant
    public SystemHealthLevel Level { get; set; }
    public string Title { get; set; } = string.Empty;      // "Her şey çalışıyor", "1 serviste sorun var"
    public string Detail { get; set; } = string.Empty;

    public DateTime? LastCheckedAt { get; set; }           // UTC; hiç kontrol yapılmadıysa boş
    public DateTime? NextManualCheckAt { get; set; }       // "Şimdi kontrol et" bu andan önce pasif
    public string? AlertEmail { get; set; }                // Maskeli; boşsa uyarı e-postası kapalı

    // Geçmiş kutuları bu andan başlar (UTC). i. kutu = HistoryStartsAt + i x CellHours, CellHours kadar sürer.
    public DateTime HistoryStartsAt { get; set; }
    public int CellHours { get; set; }

    public List<ServiceHealthResult> Services { get; set; } = [];       // Sorunlu olan önce
    public BackgroundJobsResult BackgroundJobs { get; set; } = new();
    public List<SystemHealthEventResult> RecentEvents { get; set; } = [];   // En yeni önce, en fazla 20
}

public enum SystemHealthLevel
{
    Unknown = 1,    // İlk kontrol henüz yapılmadı
    Healthy = 2,
    Slow = 3,
    Problem = 4
}

public class ServiceHealthResult
{
    public MonitoredService Service { get; set; }
    public string Name { get; set; } = string.Empty;       // "Görüntülü toplantı"
    public string Provider { get; set; } = string.Empty;   // "LiveKit"
    public ServiceHealthStatus? Status { get; set; }       // Boş: henüz bakılmadı
    public string StatusText { get; set; } = string.Empty;
    public int? ResponseMs { get; set; }                   // Cevap verdiyse
    public DateTime? DownSince { get; set; }               // Cevap vermiyorsa ilk başarısız kontrol
    public decimal? UptimePercent { get; set; }            // Son 7 gün: 99.74. Hiç ölçülmediyse boş
    public List<HealthCellResult> Cells { get; set; } = [];   // 84 kutu
}

public record HealthCellResult(HealthCellStatus Status, int ProblemMinutes);   // ProblemMinutes: Down ya da Slow süresi

public enum HealthCellStatus
{
    Healthy = 1,
    Slow = 2,
    Down = 3,
    NoData = 4,      // API kapalıydı
    Upcoming = 5,    // Henüz gelmedi
    Disabled = 6     // Geliştirme modu
}

public class BackgroundJobsResult
{
    public long EnqueuedCount { get; set; }
    public long FailedLast24Hours { get; set; }
    public string? ProblemText { get; set; }               // "Aktiflik özeti başarısız oldu"; sorun yoksa boş
    public List<RecurringJobResult> Jobs { get; set; } = [];
}

public class RecurringJobResult
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime? LastRunAt { get; set; }
    public BackgroundJobOutcome Outcome { get; set; }
    public string OutcomeText { get; set; } = string.Empty;
    public DateTime? NextRunAt { get; set; }
}

public class SystemHealthEventResult
{
    public SystemHealthEventKind Kind { get; set; }
    public MonitoredService Service { get; set; }
    public string Title { get; set; } = string.Empty;      // "LiveKit 25 dakika cevap vermedi"
    public string Detail { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }                 // Boş: sürüyor
}

public enum SystemHealthEventKind
{
    Outage = 1,    // Cevap vermedi (kesinti)
    Slow = 2,
    NoData = 3     // API kapalıydı
}