namespace ATRIA.Application.Features.MessageRetention.Results;

// "Mesajların saklanması" satırının durumu
public enum MessageRetentionState
{
    Active,         // Silme açık
    ShorteningSoon, // Kısaltma bekliyor, o güne kadar eski süre geçerli
    Paused,         // Müdür silmeyi durdurdu
    ResumingSoon    // Silme yeniden açıldı, o güne kadar hiçbir şey silinmez
}

public enum MessageRetentionChange
{
    None,
    Shorten,        // 30 gün sonra başlar
    Extend          // Hemen geçerli olur
}

public class MessageRetentionResult
{
    public MessageRetentionState State { get; set; }
    public int Years { get; set; }
    public int MinYears { get; set; }
    public int MaxYears { get; set; }

    public int? PendingYears { get; set; }      // Kısaltma bekliyorsa yeni süre (silme durdurulmuşken de durur)

    // Active'de boş. Paused'da "bugün yeniden açılırsa" silmenin başlayacağı gün (yeniden açma penceresi).
    public DateOnly? StartsOn { get; set; }
    public int MessageCount { get; set; }       // StartsOn günü silinecek mesaj ve dosya sayısı
    public int FileCount { get; set; }

    public string? ChangedByName { get; set; }  // Hiç değiştirilmediyse boş
    public DateTime? ChangedAt { get; set; }

    public bool CanEdit { get; set; }           // Müdür: true, İK: false
}

// Pencerede yıl seçilince gösterilenler (hiçbir şey değişmez)
public record MessageRetentionPreviewResult(int Years, MessageRetentionChange Change, DateOnly? StartsOn, int MessageCount, int FileCount);