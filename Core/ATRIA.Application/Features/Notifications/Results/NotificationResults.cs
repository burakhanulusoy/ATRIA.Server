using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Notifications.Results;

// Paneldeki bir satır. Bugün, Bu hafta ve Daha eski başlıklarını Angular sentAt'e göre koyar.
public record NotificationResult(
    Guid Id,
    NotificationKind Kind,
    string Title,
    string Text,
    Guid? TargetId,
    DateTime SentAt,
    bool IsRead)
{
    public static NotificationResult From(Notification notification)
    {
        return new NotificationResult(
            notification.Id,
            notification.Kind,
            notification.Title,
            notification.Text,
            notification.TargetId,
            notification.SentAt,
            notification.ReadAt is not null);
    }
}

public record NotificationListResult(int UnreadCount, IReadOnlyList<NotificationResult> Items, bool HasMore);

public record NotificationCountResult(int NewCount);