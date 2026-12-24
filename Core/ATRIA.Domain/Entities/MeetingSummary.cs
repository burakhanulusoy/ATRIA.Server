using ATRIA.Domain.Entities.Common;
using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Entities;

// Toplantının yapay zekâ özeti. Toplantı başına tek satır; not alma hiç açılmadıysa satır yoktur.
// Tutanak gibi kalıcıdır. Kim görebilir: MeetingHistoryPolicy (tutanakla aynı kural).
public class MeetingSummary : CompanyEntity
{
    public Guid MeetingId { get; set; }
    public MeetingSummaryStatus Status { get; set; }

    public string? Content { get; set; }       // Şifreli JSON (MeetingSummaryContent); sadece Ready iken dolu
    public DateTime? ReadyAt { get; set; }     // UTC. 24 saatlik düzeltme süresi buradan başlar.



    // Toplantı yöneticisi düzelttiyse. Eski hâli saklanmaz.
    public Guid? EditedById { get; set; }
    public AppUser? EditedBy { get; set; }
    public DateTime? EditedAt { get; set; }
}