using ATRIA.Domain.Entities.Common;
using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Entities;

// Birebir görüntülü arama (özel sohbetten). Toplantı DEĞİL: görev, tutanak, yapay zekâ ve kayıt yok.
// Bu tablo sadece aramanın CANLI hâli için var (kim kimi arıyor, çalıyor mu, açıldı mı, ne kadar sürdü);
// hiçbir ekranda listelenmez, raporu yok (14 Aralık 2026 kararı, WhatsApp mantığı). Görünen tek iz sohbetteki not.
// LiveKit oda adı Id'den türetilir (CallRoomNames). Çalmaya başladığı an: CreatedAt.
public class Call : CompanyEntity
{
    public Guid ConversationId { get; set; }
    public Conversation Conversation { get; set; } = null!;

    public Guid CallerId { get; set; }            // Arayan
    public AppUser Caller { get; set; } = null!;

    public Guid CalleeId { get; set; }            // Aranan
    public AppUser Callee { get; set; } = null!;

    public CallStatus Status { get; set; }
    public CallOutcome? Outcome { get; set; }     // Bitince dolar

    public DateTime? AnsweredAt { get; set; }     // UTC, aranan açtığında
    public DateTime? EndedAt { get; set; }        // UTC
    public int DurationSeconds { get; set; }      // Açılıştan bitişe (açılmadıysa 0): nottaki "12 dk"
}