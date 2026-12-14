using ATRIA.Domain.Entities.Common;
using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Entities;

// Toplantı görevinin geçmişi: her olay ayrı satır, hiç değiştirilmez (LeaveRequestHistory ile aynı mantık).
// Tutanak "kim, ne zaman onayladı / reddetti, gerekçesi" bilgisini buradan okur.
public class WorkTaskHistory : CompanyEntity
{
    public Guid WorkTaskId { get; set; }
    public WorkTask WorkTask { get; set; } = null!;

    public WorkTaskAction Action { get; set; }

    // İşlemi yapan. Boş: sistem (toplantı otomatik kapandı).
    public Guid? ActorId { get; set; }
    public AppUser? Actor { get; set; }

    // İşlemi yapanın adı, işlem ANINDAKİ haliyle (sonradan değişse de kayıt değişmez)
    public string ActorName { get; set; } = string.Empty;

    public string? Note { get; set; }      // Ret gerekçesi, iptal isteğinin gerekçesi, sistem açıklaması
}