using ATRIA.Domain.Entities.Common;

namespace ATRIA.Domain.Entities;

//// Toplantı içi grup sohbeti. Sadece toplantı sürerken yaşar: toplantı bitince (her türde) satırlar kalıcı olarak silinir.
///
public class MeetingMessage : CompanyEntity
{
    public Guid MeetingId { get; set; }
    public Meeting Meeting { get; set; } = null!;

    public Guid SenderId { get; set; }
    public AppUser Sender { get; set; } = null!;

    public string Content { get; set; } = string.Empty;
}