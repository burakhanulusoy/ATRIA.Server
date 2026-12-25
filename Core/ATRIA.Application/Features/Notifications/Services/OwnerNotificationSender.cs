using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Notifications.Models;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.Notifications.Services;

// Uygulama sahibinin ziline yazan yer. Metinler OwnerNotificationTexts'te.
public class OwnerNotificationSender(
    IUserReadService userReadService,
    NotificationSender notifications,
    ILogger<OwnerNotificationSender> logger)
{
    // Yazılamazsa false döner. Sadece servis kesintisi buna bakar (veritabanı dönünce yeniden dener).
    public async Task<bool> SendAsync(NotificationKind kind, NotificationContent content, Guid? targetId = null)
    {
        try
        {
            bool allSent = true;
            foreach (Guid ownerId in await userReadService.GetAppOwnerIdsAsync())
            {
                allSent &= await notifications.SendAsync(null, ownerId, kind, content, targetId);
            }

            return allSent;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Uygulama sahibine bildirim gönderilemedi. Tür: {Kind}", kind);
            return false;
        }
    }
}