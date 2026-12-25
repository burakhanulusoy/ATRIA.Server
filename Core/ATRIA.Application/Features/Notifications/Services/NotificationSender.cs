using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Realtime;
using ATRIA.Application.Features.Notifications.Helpers;
using ATRIA.Application.Features.Notifications.Models;
using ATRIA.Application.Features.Notifications.Results;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.Notifications.Services;

// Zile bildirim yazan TEK yer. Diğer modüller asıl iş kaydedildikten SONRA çağırır:
// bildirim yazılamazsa iş geri alınmaz, loga yazılır.
public class NotificationSender(INotificationStore store, INotificationsNotifier notifier, ILogger<NotificationSender> logger)
{
    // Yazılamazsa false döner; çağıranın çoğu buna bakmaz
    public async Task<bool> SendAsync(Guid? companyId, Guid userId, NotificationKind kind, NotificationContent content, Guid? targetId = null)
    {
        try
        {
            Notification notification = Create(companyId, userId, kind, content);
            notification.TargetId = targetId;

            await store.AddAsync(notification);
            await PublishAsync(userId, notification);
            return true;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Bildirim gönderilemedi. Kişi: {UserId}, tür: {Kind}", userId, kind);
            return false;
        }
    }

    // Birleşen bildirim: kişinin bu türde tek satırı vardır.
    //   Sayı arttı  → yeni bildirim gibi: üste çıkar, okunmadı olur, zildeki sayı artar
    //   Sayı azaldı → sadece metin değişir
    //   Sayı 0 oldu → kendiliğinden okundu olur
    public async Task UpdateGroupAsync(Guid companyId, Guid userId, NotificationKind kind, int itemCount, NotificationContent content)
    {
        try
        {
            Notification? notification = await store.FindGroupAsync(userId, kind);
            if (notification is null)
            {
                await OpenGroupAsync(companyId, userId, kind, itemCount, content);
                return;
            }

            bool hasNewItem = itemCount > notification.ItemCount;
            if (!hasNewItem && itemCount == notification.ItemCount && content.Text == notification.Text)
            {
                return;
            }

            notification.ItemCount = itemCount;
            notification.Title = content.Title;
            notification.Text = content.Text;

            if (hasNewItem)
            {
                notification.SentAt = DateTime.UtcNow;
                notification.ReadAt = null;
            }
            else if (itemCount == 0)
            {
                notification.ReadAt ??= DateTime.UtcNow;
            }

            await store.SaveAsync(notification);
            await PublishAsync(userId, hasNewItem ? notification : null);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Birleşen bildirim güncellenemedi. Kişi: {UserId}, tür: {Kind}", userId, kind);
        }
    }

    // Kişinin bütün sekmelerine. newNotification boşsa yeni bildirim yok: panel açıldı, okundu ya da bir metin değişti.
    public async Task PublishAsync(Guid userId, Notification? newNotification)
    {
        int newCount = await store.CountNewAsync(userId);

        await notifier.ChangedAsync(userId, new NotificationsChangedMessage(
            newCount,
            newNotification is null ? null : NotificationResult.From(newNotification),
            newNotification is not null && NotificationSounds.PlaysFor(newNotification.Kind)));
    }

    private async Task OpenGroupAsync(Guid companyId, Guid userId, NotificationKind kind, int itemCount, NotificationContent content)
    {
        if (itemCount == 0)
        {
            return;
        }

        Notification notification = Create(companyId, userId, kind, content);
        notification.ItemCount = itemCount;

        if (await store.AddAsync(notification))
        {
            await PublishAsync(userId, notification);
            return;
        }

        // Aynı anda gelen başka bir talep satırı açtı: o satır güncellenir
        await UpdateGroupAsync(companyId, userId, kind, itemCount, content);
    }

    private static Notification Create(Guid? companyId, Guid userId, NotificationKind kind, NotificationContent content)
    {
        return new Notification
        {
            CompanyId = companyId,
            UserId = userId,
            Kind = kind,
            Title = content.Title,
            Text = content.Text,
            SentAt = DateTime.UtcNow
        };
    }
}