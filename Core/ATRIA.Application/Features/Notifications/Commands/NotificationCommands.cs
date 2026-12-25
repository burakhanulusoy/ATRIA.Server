using ATRIA.Application.Base;
using ATRIA.Application.Features.Notifications.Results;
using MediatR;

namespace ATRIA.Application.Features.Notifications.Commands;

// Üçü de zilin yeni sayısını döner

public record MarkNotificationsSeenCommand : IRequest<BaseResult<NotificationCountResult>>;

public record MarkNotificationReadCommand(Guid NotificationId) : IRequest<BaseResult<NotificationCountResult>>;

public record MarkAllNotificationsReadCommand : IRequest<BaseResult<NotificationCountResult>>;