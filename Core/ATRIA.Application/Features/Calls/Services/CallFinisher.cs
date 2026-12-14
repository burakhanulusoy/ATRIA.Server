using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Realtime;
using ATRIA.Application.Features.Calls.Helpers;
using ATRIA.Application.Features.Messaging.Helpers;
using ATRIA.Application.Features.Messaging.Results;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.Calls.Services;

// Aramayı bitiren TEK yer (toplantılardaki MeetingCloser gibi). Çağıranlar:
//   Aranan reddetti (DeclineCallHandler)            -> Declined
//   Arayan vazgeçti / 30 sn doldu (CancelCallHandler) -> Missed
//   Biri kapattı (EndCallHandler)                     -> Completed
//   45 sn yedek kontrolü (CallRingTimeoutJob)         -> Missed
//   Biri odadan gerçekten ayrıldı (CallWebhookProcessor) -> açıldıysa Completed, çalıyorsa Missed
//   Biri toplantıya katıldı (EndOpenCallForUserAsync)  -> açıldıysa Completed, çalıyorsa Missed
// Hepsinde aynı şeyler olur: kayıt bitti olarak işaretlenir, sohbete not düşer (okunmamış sayısı ve liste önizlemesi
// buradan), LiveKit odası kapanır, iki tarafa CallEnded ve yeni not (MessageCreated) gider; görüşme açılmışsa
// iki tarafın durumu "Görüşmede"den eski hâline döner.
public class CallFinisher(
    IRepository<Call> callRepository,
    IRepository<Conversation> conversationRepository,
    IRepository<Message> messageRepository,
    MessageResultBuilder messageResultBuilder,
    IMessagingNotifier messagingNotifier,
    CallNotificationService notifications,
    ILiveKitService liveKit,
    IUnitOfWork unitOfWork,
    ILogger<CallFinisher> logger)
{
    // call: TAKİP EDİLEREK yüklenmiş olmalı. Arama zaten bittiyse hiçbir şey yapmaz ve false döner.
    // endedById: bitiren kişi (sistem bitirdiyse null).
    public async Task<bool> FinishAsync(Call call, CallEndReason reason, Guid? endedById, CancellationToken cancellationToken = default)
    {
        if (call.Status == CallStatus.Ended)
        {
            return false;
        }

        DateTime endedAt = DateTime.UtcNow;
        bool wasAnswered = call.Status == CallStatus.Active;
        call.Status = CallStatus.Ended;
        call.EndedAt = endedAt;
        call.Outcome = CallRules.OutcomeFor(reason, wasAnswered);
        call.DurationSeconds = call.AnsweredAt is null ? 0 : Math.Max(0, (int)(endedAt - call.AnsweredAt.Value).TotalSeconds);

        // ---------- Sohbete not ----------
        // Göndereni ARAYAN: not onun tarafında durur; okunmamış sayısına sadece arananda ve sadece cevapsızsa girer.
        Conversation conversation = (await conversationRepository.GetByIdAsync(call.ConversationId, c => c.Members))!;

        var message = new Message
        {
            CompanyId = call.CompanyId,
            ConversationId = call.ConversationId,
            Kind = MessageKind.Call,
            SenderId = call.CallerId,
            Content = string.Empty,
            IsEncrypted = false,
            CallId = call.Id
        };
        messageRepository.Add(message);
        conversation.LastMessageAt = endedAt;

        // "Sohbeti sil" ile listeden kaldırdıysa yeni not gelince geri döner (normal mesajdaki gibi)
        foreach (ConversationMember member in conversation.Members)
        {
            member.IsHidden = false;
        }

        // Arama ve not TEK kayıtta: biri yazılıp diğeri yarım kalmaz
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Kayıttan SONRA: LiveKit'e ulaşılamazsa arama yine biter (oda boş kalınca kendisi kapanır)
        try
        {
            await liveKit.DeleteRoomAsync(CallRoomNames.For(call.Id), cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Arama odası kapatılamadı. Arama: {CallId}", call.Id);
        }

        await notifications.EndedAsync(call, reason, endedById);
        await PublishNoteAsync(call, message.Id, cancellationToken);
        if (wasAnswered)
        {
            await notifications.PresenceChangedAsync(call);   // "Görüşmede" bitti
        }

        return true;
    }

    // Kişinin çalan ya da süren araması varsa bitirir (toplantıya katıldı: toplantı görüşmeden önemli).
    // Araması yoksa hiçbir şey yapmaz.
    public async Task EndOpenCallForUserAsync(Guid userId, CallEndReason reason, CancellationToken cancellationToken = default)
    {
        Call? call = await callRepository.GetFirstAsync(c => c.Status != CallStatus.Ended && (c.CallerId == userId || c.CalleeId == userId));
        if (call is not null)
        {
            await FinishAsync(call, reason, userId, cancellationToken);
        }
    }

    // Notu iki tarafın sohbet ekranına ekle (normal mesajla aynı şekil ve aynı yayın)
    private async Task PublishNoteAsync(Call call, Guid messageId, CancellationToken cancellationToken)
    {
        try
        {
            MessageResult result = await messageResultBuilder.BuildOneAsync(messageId, cancellationToken);
            await messagingNotifier.MessageCreatedAsync(new MessageAudience(call.CompanyId, [call.CallerId, call.CalleeId]), result);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Arama notu yayınlanamadı. Arama: {CallId}", call.Id);
        }
    }
}