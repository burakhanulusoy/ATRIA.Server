using ATRIA.Application.Base;
using ATRIA.Application.Features.Notifications.Results;
using MediatR;

namespace ATRIA.Application.Features.Notifications.Queries;

public record GetNotificationCountQuery : IRequest<BaseResult<NotificationCountResult>>;

// İlk açılış: BeforeId boş. Aşağı kaydırınca: ekrandaki en eski bildirimin Id'si.
public record GetNotificationsQuery(bool UnreadOnly, Guid? BeforeId, int? Take) : IRequest<BaseResult<NotificationListResult>>;