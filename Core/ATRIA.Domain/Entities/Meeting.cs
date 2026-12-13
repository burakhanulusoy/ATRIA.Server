using ATRIA.Domain.Entities.Common;
using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Entities;

// Toplantının KAYDI ve canlı durumu (kim yönetici, sürüyor mu). Toplantı tamamen veritabanında yaşar:
// API yeniden başlasa da hiçbir şey kaybolmaz. Görüntü ve ses LiveKit'te; LiveKit odasının adı Id'den türetilir.
public class Meeting : CompanyEntity
{
    public string Title { get; set; } = string.Empty;
    public MeetingType Type { get; set; }

    // Departman toplantısında hangi kat (görünürlük buna göre). Şirket geneli ve gizlide boş.
    public Guid? DepartmentId { get; set; }
    public Department? Department { get; set; }

    // Açan kişi (değişmez) ve şu anki yönetici (devredilebilir, düşerse 60 saniye sonra sıradakine geçer)
    public Guid CreatedById { get; set; }
    public AppUser CreatedBy { get; set; } = null!;
    public Guid OwnerId { get; set; }
    public AppUser Owner { get; set; } = null!;

    public MeetingStatus Status { get; set; }
    public int Capacity { get; set; }                 // Şirket varsayılanıyla başlar, yönetici artırabilir (en fazla 50)

    public DateTime StartedAt { get; set; }           // UTC
    public DateTime? EndedAt { get; set; }            // UTC
    public MeetingEndReason? EndReason { get; set; }

    public ICollection<MeetingParticipant> Participants { get; set; } = [];
}