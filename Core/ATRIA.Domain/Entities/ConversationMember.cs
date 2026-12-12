using ATRIA.Domain.Entities.Common;

namespace ATRIA.Domain.Entities;

// Bir kişinin bir sohbetteki KENDİNE ÖZEL bilgileri.
// - Özel sohbet: iki satır = iki üye (sohbet başlarken oluşur).
// - Kanal: üyelik departmandan hesaplanır; bu satır sadece kişi bir şey yaptığında oluşur (okudu, sessize aldı...).
public class ConversationMember : CompanyEntity
{
    public Guid ConversationId { get; set; }
    public Conversation Conversation { get; set; } = null!;

    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;

    // Son okuduğu mesajın sıra numarası. Okunmamış = bundan büyük sıra numaralı mesajlar.
    public long LastReadSequence { get; set; }

    // "Sohbeti temizle": bu sıra numarası ve öncesi BU KİŞİYE gösterilmez (karşı taraf etkilenmez)
    public long ClearedBeforeSequence { get; set; }

    public bool IsHidden { get; set; }    // "Sohbeti sil": listeden kalktı; yeni mesaj gelince geri döner
    public bool IsMuted { get; set; }     // Sessize alındı: bildirim sesi yok
    public bool IsPinned { get; set; }    // Listenin üstüne sabitlendi
}