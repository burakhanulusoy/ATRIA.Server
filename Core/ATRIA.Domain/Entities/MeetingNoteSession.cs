using ATRIA.Domain.Entities.Common;
using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Entities;

// Bir toplantıda not alma. Toplantı başına TEK satır: durdurulup yeniden başlatılınca aynı satır güncellenir.
// Satır yoksa o toplantıda not alma hiç açılmamıştır.
public class MeetingNoteSession : CompanyEntity
{
    public Guid MeetingId { get; set; }
    public Meeting Meeting { get; set; } = null!;

    public bool IsActive { get; set; }
    public DateTime StartedAt { get; set; }          // Son başlatılışı (UTC)
    public DateTime? StoppedAt { get; set; }
    public MeetingNoteStopReason? StopReason { get; set; }

    // Her başlatmada ve her "Devam et"te bir artar. Zamanlanmış "devam etsin mi?" işi kendi numarasını taşır;
    // numara değiştiyse iş eskimiştir ve hiçbir şey yapmaz.
    public int Round { get; set; }

    // Yöneticiye "devam etsin mi?" soruldu, cevap bekleniyor
    public DateTime? ContinueAskedAt { get; set; }

    // Bağlantı uzun süre koptuğu için bir konuşma hiç gelemedi: özetin altında "özet eksik olabilir" yazar
    public bool HasLostSpeech { get; set; }


}