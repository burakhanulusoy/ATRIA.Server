using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Notifications.Helpers;

// Hangi bildirimler ses çıkarır? Sadece önemli olanlar, diğerlerinde zildeki sayı sessizce artar.
// Kişinin ayarına, toplantıda ya da Meşgul olmasına Angular bakar.
public static class NotificationSounds
{
    public static bool PlaysFor(NotificationKind kind)
    {
        return kind is NotificationKind.LeaveApproved
            or NotificationKind.LeaveRejected
            or NotificationKind.LeaveCancelled
            or NotificationKind.LeaveShortened
            or NotificationKind.LeaveApprovalsWaiting
            or NotificationKind.PasswordChanged
            or NotificationKind.PhoneChanged
            or NotificationKind.PhoneChangeScheduled
            or NotificationKind.EmailChanged
            or NotificationKind.AccountSecured
            or NotificationKind.SecurityAlert
            or NotificationKind.OwnerUrgentSupportTicket
            or NotificationKind.OwnerServiceDown
            or NotificationKind.OwnerSecurityAlert;
    }
}