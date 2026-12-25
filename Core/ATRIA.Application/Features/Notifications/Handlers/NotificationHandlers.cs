using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Notifications.Commands;
using ATRIA.Application.Features.Notifications.Queries;
using ATRIA.Application.Features.Notifications.Results;
using ATRIA.Application.Features.Notifications.Services;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.Notifications.Handlers;

// Zil. Bütün işlemler token'daki kişinin kendi bildirimlerinde yapılır.

public class GetNotificationCountHandler(INotificationStore store, ICurrentUserService currentUser)
    : IRequestHandler<GetNotificationCountQuery, BaseResult<NotificationCountResult>>
{
    public async Task<BaseResult<NotificationCountResult>> Handle(GetNotificationCountQuery request, CancellationToken cancellationToken)
    {
        int newCount = await store.CountNewAsync(currentUser.UserId!.Value, cancellationToken);
        return BaseResult<NotificationCountResult>.Success(new NotificationCountResult(newCount));
    }
}

public class GetNotificationsHandler(INotificationStore store, ICurrentUserService currentUser)
    : IRequestHandler<GetNotificationsQuery, BaseResult<NotificationListResult>>
{
    private const int DefaultTake = 30;

    public async Task<BaseResult<NotificationListResult>> Handle(GetNotificationsQuery request, CancellationToken cancellationToken)
    {
        Guid userId = currentUser.UserId!.Value;
        int take = request.Take ?? DefaultTake;

        // Bir fazlası istenir: geldiyse daha eski bildirim var
        List<Notification> notifications = await store.GetPageAsync(userId, request.UnreadOnly, request.BeforeId, take + 1, cancellationToken);
        int unreadCount = await store.CountUnreadAsync(userId, cancellationToken);

        return BaseResult<NotificationListResult>.Success(new NotificationListResult(
            unreadCount,
            notifications.Take(take).Select(NotificationResult.From).ToList(),
            notifications.Count > take));
    }
}

// Panel açıldı: zildeki sayı sıfırlanır, mavi noktalar kalır
public class MarkNotificationsSeenHandler(INotificationStore store, NotificationSender sender, ICurrentUserService currentUser)
    : IRequestHandler<MarkNotificationsSeenCommand, BaseResult<NotificationCountResult>>
{
    public async Task<BaseResult<NotificationCountResult>> Handle(MarkNotificationsSeenCommand request, CancellationToken cancellationToken)
    {
        Guid userId = currentUser.UserId!.Value;

        await store.MarkSeenAsync(userId, DateTime.UtcNow, cancellationToken);
        await sender.PublishAsync(userId, null);   // Diğer sekmelerdeki zil de sıfırlansın

        return BaseResult<NotificationCountResult>.Success(new NotificationCountResult(await store.CountNewAsync(userId, cancellationToken)));
    }
}

public class MarkNotificationReadHandler(INotificationStore store, NotificationSender sender, ICurrentUserService currentUser)
    : IRequestHandler<MarkNotificationReadCommand, BaseResult<NotificationCountResult>>
{
    public async Task<BaseResult<NotificationCountResult>> Handle(MarkNotificationReadCommand request, CancellationToken cancellationToken)
    {
        Guid userId = currentUser.UserId!.Value;

        // Başkasının bildirimi de "bulunamadı": varlığı sızmasın
        if (!await store.MarkReadAsync(userId, request.NotificationId, DateTime.UtcNow, cancellationToken))
        {
            return BaseResult<NotificationCountResult>.NotFound("Bildirim bulunamadı.");
        }

        await sender.PublishAsync(userId, null);

        return BaseResult<NotificationCountResult>.Success(new NotificationCountResult(await store.CountNewAsync(userId, cancellationToken)));
    }
}

public class MarkAllNotificationsReadHandler(INotificationStore store, NotificationSender sender, ICurrentUserService currentUser)
    : IRequestHandler<MarkAllNotificationsReadCommand, BaseResult<NotificationCountResult>>
{
    public async Task<BaseResult<NotificationCountResult>> Handle(MarkAllNotificationsReadCommand request, CancellationToken cancellationToken)
    {
        Guid userId = currentUser.UserId!.Value;

        await store.MarkAllReadAsync(userId, DateTime.UtcNow, cancellationToken);
        await sender.PublishAsync(userId, null);

        return BaseResult<NotificationCountResult>.Success(new NotificationCountResult(0));
    }
}