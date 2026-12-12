namespace ATRIA.Domain.Enums;

// Talebin şu anki durumu; kimde beklediği de buradan anlaşılır
public enum LeaveStatus
{
    PendingManager = 1,          // Departman yöneticisinin onayında
    PendingHumanResources = 2,   // İK onayında
    Approved = 3,
    Rejected = 4,
    Cancelled = 5
}