using ATRIA.Domain.Entities.Common;
using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Entities;

// Talebin geçmişi: her olay ayrı satır, hiç değiştirilmez
public class LeaveRequestHistory : CompanyEntity
{
    public Guid LeaveRequestId { get; set; }
    public LeaveRequest LeaveRequest { get; set; } = null!;

    public LeaveAction Action { get; set; }

    public Guid ActorId { get; set; }              // İşlemi yapan
    public AppUser Actor { get; set; } = null!;

    public string? Note { get; set; }              // Onay notu, ret gerekçesi, iptal açıklaması
}