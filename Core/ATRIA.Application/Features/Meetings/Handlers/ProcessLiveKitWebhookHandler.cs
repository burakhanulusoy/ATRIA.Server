using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Meetings.Commands;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.Meetings.Handlers;

// LiveKit olaylarının işlendiği TEK yer: toplantının canlı durumu bu olaylarla veritabanına yazılır.
//   participant_joined -> kişi odaya bağlandı (IsConnected, giriş saati)
//   participant_left   -> kişi ayrıldı (bağlı kaldığı süre eklenir)
//   room_finished      -> oda 5 dakika boş kaldı: toplantı otomatik kapanır
// Sonraki adımlarda eklenecek: yönetici düşünce 60 saniye işi (4. adım), görev dağıtımı (5. adım).
//
// Webhook token'sız gelir: önce toplantının şirketi bulunur ve şirket kapsamı açılır (IBackgroundCompanyScope),
// sonra bütün sorgular her zamanki gibi şirket filtresiyle çalışır. İmza zaten endpoint'te doğrulandı.
public class ProcessLiveKitWebhookHandler(
    IMeetingReadService meetingReadService,
    IBackgroundCompanyScope companyScope,
    IRepository<Meeting> meetingRepository,
    MeetingNotificationService notifications,
    IUnitOfWork unitOfWork,
    ILogger<ProcessLiveKitWebhookHandler> logger) : IRequestHandler<ProcessLiveKitWebhookCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(ProcessLiveKitWebhookCommand request, CancellationToken cancellationToken)
    {
        LiveKitWebhookEvent webhookEvent = request.Event;
        logger.LogInformation("LiveKit olayı: {EventType}, oda: {RoomName}, kişi: {UserId}",
            webhookEvent.EventType, webhookEvent.RoomName, webhookEvent.UserId);

        // Bizim toplantı odamız değilse (eski test odaları) yok say
        if (!MeetingRoomNames.TryParse(webhookEvent.RoomName, out Guid meetingId))
        {
            return BaseResult<bool>.Success(true);
        }

        Guid? companyId = await meetingReadService.GetMeetingCompanyIdAsync(meetingId, cancellationToken);
        if (companyId is null)
        {
            logger.LogWarning("Webhook'taki toplantı bulunamadı: {MeetingId}", meetingId);
            return BaseResult<bool>.Success(true);
        }

        companyScope.Enter(companyId.Value);

        // Katılımcılarıyla birlikte (takip edilir: değişiklikler tek SaveChanges ile yazılır)
        Meeting? meeting = await meetingRepository.GetByIdAsync(meetingId, m => m.Participants);
        if (meeting is null)
        {
            return BaseResult<bool>.Success(true);
        }

        bool changed = false;
        switch (webhookEvent.EventType)
        {
            case "participant_joined":
                changed = MarkJoined(meeting, webhookEvent);
                break;

            case "participant_left":
                changed = MarkLeft(meeting, webhookEvent.UserId, webhookEvent.OccurredAt);
                break;

            case "room_finished":
                changed = CloseAutomatically(meeting, webhookEvent.OccurredAt);
                break;
        }

        if (changed)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await notifications.MeetingsChangedAsync(meeting);   // Listelerdeki "6/10 kişi" ve "sürüyor" güncellensin
        }

        return BaseResult<bool>.Success(true);
    }

    private bool MarkJoined(Meeting meeting, LiveKitWebhookEvent webhookEvent)
    {
        MeetingParticipant? participant = meeting.Participants.FirstOrDefault(p => p.UserId == webhookEvent.UserId);
        if (participant is null)
        {
            // Bilet sadece içeri alınana verilir; buraya düşmemeli
            logger.LogWarning("Toplantıda kaydı olmayan biri bağlandı. Toplantı: {MeetingId}, kişi: {UserId}", meeting.Id, webhookEvent.UserId);
            return false;
        }

        // Aynı olay iki kez gelirse (webhook tekrarı) ikinci kez sayılmaz
        if (participant.IsConnected)
        {
            return false;
        }

        participant.IsConnected = true;
        participant.FirstJoinedAt ??= webhookEvent.OccurredAt;
        participant.LastJoinedAt = webhookEvent.OccurredAt;
        return true;
    }

    private static bool MarkLeft(Meeting meeting, Guid? userId, DateTime occurredAt)
    {
        MeetingParticipant? participant = meeting.Participants.FirstOrDefault(p => p.UserId == userId);
        if (participant is null || !participant.IsConnected)
        {
            return false;
        }

        Disconnect(participant, occurredAt);
        return true;
    }

    // Oda 5 dakika boş kaldı (LiveKit departure_timeout) ya da hiç kimse girmedi (empty_timeout)
    private static bool CloseAutomatically(Meeting meeting, DateTime occurredAt)
    {
        // Yönetici "bitir" dediyse (3. adım) toplantı zaten bitmiştir
        if (meeting.Status != MeetingStatus.Live)
        {
            return false;
        }

        meeting.Status = MeetingStatus.Ended;
        meeting.EndedAt = occurredAt;
        meeting.EndReason = MeetingEndReason.AutoClosed;

        // Ayrılma olayı kaçmış biri kaldıysa (olmamalı) süresini kapat
        foreach (MeetingParticipant participant in meeting.Participants.Where(p => p.IsConnected))
        {
            Disconnect(participant, occurredAt);
        }

        // 5. adımda: kabul edilmiş görevler kişilere düşer, cevaplanmamış ve reddedilmişler iptal olur
        return true;
    }

    private static void Disconnect(MeetingParticipant participant, DateTime occurredAt)
    {
        participant.IsConnected = false;
        participant.LastLeftAt = occurredAt;

        if (participant.LastJoinedAt is not null && occurredAt > participant.LastJoinedAt.Value)
        {
            participant.ConnectedSeconds += (int)(occurredAt - participant.LastJoinedAt.Value).TotalSeconds;
        }
    }
}