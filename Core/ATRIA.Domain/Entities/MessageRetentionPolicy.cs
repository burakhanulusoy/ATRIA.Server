using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities.Common;

namespace ATRIA.Domain.Entities;

// Bir şirketin mesajları ne kadar saklanır (şirket başına tek satır). Satır yoksa müdür hiç dokunmamıştır: 5 yıl, silme açık.
// CompanyEntity'den türemiyor: gece işinin token'ı yok, şirket koşulu her sorguda ELLE yazılır (CompanyAiSetting gibi).
public class MessageRetentionPolicy : BaseEntity
{
    public Guid CompanyId { get; set; }

    public int Years { get; set; } = MessageRetentionLimits.DefaultYears;

    // Kısaltma bekliyor: yeni süre ve başlayacağı gün. O güne kadar Years geçerli.
    public int? PendingYears { get; set; }
    public DateOnly? PendingFrom { get; set; }

    // Müdür silmeyi durdurdu (dava ya da inceleme). Doluyken hiçbir mesaj silinmez.
    public DateTime? PausedAt { get; set; }

    // Silme yeniden açıldı ama bu güne kadar başlamıyor
    public DateOnly? ResumesOn { get; set; }

    // Son değişikliği yapan müdür ("Selim Ertürk değiştirdi, 10 Mart 2034")
    public string? ChangedByName { get; set; }
    public DateTime? ChangedAt { get; set; }

    // Günü gelen değişikliği işler. Durdurulmuşken bekleyen kısaltma da durur.
    public void Settle(DateOnly today)
    {
        if (PausedAt is not null)
        {
            return;
        }

        if (PendingYears is int years && PendingFrom <= today)
        {
            Years = years;
            ClearPending();
        }

        if (ResumesOn <= today)
        {
            ResumesOn = null;
        }
    }

    // Bugün hangi günden eski mesajlar silinir? Silme durdurulmuşsa ya da beklemedeyse null.
    public DateOnly? GetDeleteBefore(DateOnly today)
    {
        Settle(today);

        return PausedAt is null && ResumesOn is null ? today.AddYears(-Years) : null;
    }

    public void ClearPending()
    {
        PendingYears = null;
        PendingFrom = null;
    }
}