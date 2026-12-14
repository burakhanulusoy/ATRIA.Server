using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Realtime;
using ATRIA.Application.Features.Office.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.Calls.Services;

// Aramanın canlı bildirimleri. Kayıt bu noktada veritabanına yazılmıştır: bildirim hata verirse işlem geri alınmaz,
// loga yazılır (Angular sayfa yenilenince GET /api/calls/current ile doğru hâli alır).
public class CallNotificationService(
    ICallNotifier notifier,
    IImageStorage imageStorage,
    PresenceService presenceService,
    ILogger<CallNotificationService> logger)
{
    // Arananın bütün sekmelerinde çalar
    public async Task IncomingAsync(Call call, AppUser caller)
    {
        try
        {
            string? photoUrl = imageStorage.GetProfilePhotoUrl(caller.ProfilePhotoPath);
            await notifier.IncomingAsync(call.CalleeId, new CallIncomingMessage(call.Id, call.ConversationId, caller.Id, caller.FullName, photoUrl));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Arama bildirimi gönderilemedi. Arama: {CallId}", call.Id);
        }
    }

    // İki tarafa: arayan görüntüyü bekler, arananın diğer sekmelerinde çalma durur
    public async Task AcceptedAsync(Call call)
    {
        try
        {
            await notifier.AcceptedAsync([call.CallerId, call.CalleeId], new CallAcceptedMessage(call.Id));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Arama açıldı bildirimi gönderilemedi. Arama: {CallId}", call.Id);
        }
    }

    // İki tarafın ofisteki durumu: görüşme açılınca "Görüşmede", bitince eski hâline döner
    public async Task PresenceChangedAsync(Call call)
    {
        try
        {
            await presenceService.BroadcastAsync(call.CompanyId, [call.CallerId, call.CalleeId]);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Görüşme durumu yayınlanamadı. Arama: {CallId}", call.Id);
        }
    }

    // İki tarafa: arama bitti (sonuç ve neden)
    public async Task EndedAsync(Call call, CallEndReason reason, Guid? endedById)
    {
        try
        {
            var message = new CallEndedMessage(call.Id, call.Outcome!.Value, reason, endedById);
            await notifier.EndedAsync([call.CallerId, call.CalleeId], message);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Arama bitti bildirimi gönderilemedi. Arama: {CallId}", call.Id);
        }
    }
}