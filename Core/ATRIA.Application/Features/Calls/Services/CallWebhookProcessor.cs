using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Calls.Helpers;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.Calls.Services;

// Birebir arama odalarının LiveKit olayları (çağıran: ProcessLiveKitWebhookHandler, oda adı "call-..." ise).
//   participant_left -> taraflardan biri odadan GERÇEKTEN ayrıldı: görüşme hemen biter (14 Aralık 2026 kararı).
//                       Kısa kopmaları LiveKit kendisi toparlar; bu olay ancak bağlantı geri getirilemezse ya da sekme
//                       kapanınca gelir. Arayan çalarken ayrıldıysa: cevapsız (45 saniyeyi beklemeye gerek yok).
//   room_finished    -> oda kapandı ama arama hâlâ açık görünüyor (kaçan olay): kapat.
// Arama zaten bittiyse (CallFinisher odayı kapattığında gelen olaylar) hiçbir şey yapılmaz.
public class CallWebhookProcessor(
    ICallReadService callReadService,
    IBackgroundCompanyScope companyScope,
    IRepository<Call> callRepository,
    CallFinisher callFinisher,
    ILiveKitService liveKit,
    ILogger<CallWebhookProcessor> logger)
{
    public async Task HandleAsync(Guid callId, LiveKitWebhookEvent webhookEvent, CancellationToken cancellationToken)
    {
        if (webhookEvent.EventType != "participant_left" && webhookEvent.EventType != "room_finished")
        {
            return;
        }

        // Webhook token'sız gelir: aramanın şirketinin kapsamına gir (toplantılardaki gibi)
        Guid? companyId = await callReadService.GetCallCompanyIdAsync(callId, cancellationToken);
        if (companyId is null)
        {
            logger.LogWarning("Webhook'taki arama bulunamadı: {CallId}", callId);
            return;
        }

        companyScope.Enter(companyId.Value);

        Call? call = await callRepository.GetByIdAsync(callId);
        if (call is null || call.Status == CallStatus.Ended)
        {
            return;
        }

        if (webhookEvent.EventType == "room_finished")
        {
            CallEndReason reason = call.Status == CallStatus.Ringing ? CallEndReason.NoAnswer : CallEndReason.Disconnected;
            await callFinisher.FinishAsync(call, reason, endedById: null, cancellationToken);
            return;
        }

        // ---------- participant_left ----------
        if (webhookEvent.UserId is not Guid userId || (userId != call.CallerId && userId != call.CalleeId))
        {
            return;
        }

        // Aynı kişi başka bir bağlantıyla hâlâ odadaysa (ikinci sekme) eski bağlantının ayrılması sayılmaz
        if (await liveKit.IsInRoomAsync(CallRoomNames.For(call.Id), userId, cancellationToken))
        {
            return;
        }

        CallEndReason leftReason = call.Status == CallStatus.Ringing ? CallEndReason.Cancelled : CallEndReason.Disconnected;
        await callFinisher.FinishAsync(call, leftReason, userId, cancellationToken);
    }
}