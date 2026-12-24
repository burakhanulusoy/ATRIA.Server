using ATRIA.Domain.Entities.Common;
using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Entities;

// Kişinin bir toplantıdaki not alma cevabı. Cevap değişince satır GÜNCELLENMEZ, yenisi eklenir; geçerli olan en yenisidir.
// Kabul ve vazgeçme kanıt olarak 2 yıl saklanır, hiçbir ekranda görünmez. "İstemiyorum" toplantı bitince silinir.
public class MeetingNoteConsent : CompanyEntity
{
    public Guid MeetingId { get; set; }
    public Guid UserId { get; set; }
    public MeetingNoteDecision Decision { get; set; }
    public int NoticeVersion { get; set; }     // Gördüğü yazının sürümü (MeetingNotesNotice)
}