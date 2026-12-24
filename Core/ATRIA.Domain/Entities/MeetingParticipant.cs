using ATRIA.Domain.Entities.Common;
using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Entities;

// Bir kişinin bir toplantıyla ilişkisi: davet, bekleme odası, içeride, çıkarıldı...
// Kişi başına TEK satır: Wi-Fi kopup geri gelse de yeni satır açılmaz, bağlantı alanları güncellenir.
// Bağlantı bilgisini LiveKit'in webhook'ları doldurur (biri bağlandı / ayrıldı).
public class MeetingParticipant : CompanyEntity
{
    public Guid MeetingId { get; set; }
    public Meeting Meeting { get; set; } = null!;

    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public MeetingParticipantStatus Status { get; set; }
    public Guid? InvitedById { get; set; }            // Davetle geldiyse davet eden

    // Davet edilip gelmedi, toplantı yöneticisi özeti onunla paylaştı (UTC)
    public DateTime? SummarySharedAt { get; set; }

    // ---------- Bağlantı (LiveKit webhook'larından) ----------
    public bool IsConnected { get; set; }             // Şu an odaya bağlı mı
    public DateTime? FirstJoinedAt { get; set; }      // İlk bağlandığı an (UTC)
    public DateTime? LastJoinedAt { get; set; }       // Son bağlandığı an
    public DateTime? LastLeftAt { get; set; }         // Son ayrıldığı an
    public int ConnectedSeconds { get; set; }         // Toplam bağlı kaldığı süre: her ayrılışta eklenir (raporlar)

    // LiveKit'in ŞU ANKİ bağlantıya verdiği numara (participant sid). Aynı kişi ikinci sekmeden girer ya da sayfayı
    // yenilerse eski bağlantının "ayrıldı" olayı geç gelebilir; numarası tutmayan olay yok sayılır.
    public string? LiveKitSessionId { get; set; }
}