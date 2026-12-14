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
//   participant_joined -> kişi odaya bağlandı (IsConnected, giriş saati, "Toplantıda" durumu)
//   participant_left   -> kişi ayrıldı (bağlı kaldığı süre eklenir, durumu eski hâline döner)
//   room_finished      -> oda 5 dakika boş kaldı: toplantı otomatik kapanır (MeetingCloser)
// Sonraki adımlarda eklenecek: yönetici düşünce 60 saniye işi (4. adım).
//
// Webhook token'sız gelir: önce toplantının şirketi bulunur ve şirket kapsamı açılır (IBackgroundCompanyScope),
// sonra bütün sorgular her zamanki gibi şirket filtresiyle çalışır. İmza zaten endpoint'te doğrulandı.
public class ProcessLiveKitWebhookHandler(
    IMeetingReadService meetingReadService,
    IBackgroundCompanyScope companyScope,
    IRepository<Meeting> meetingRepository,
    MeetingCloser meetingCloser,
    MeetingNotificationService notifications,
    ILiveKitService liveKit,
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

        switch (webhookEvent.EventType)
        {
            case "participant_joined":
                await HandleJoinedAsync(meeting, webhookEvent, cancellationToken);
                break;

            case "participant_left":
                await HandleLeftAsync(meeting, webhookEvent, cancellationToken);
                break;

            case "room_finished":
                // Oda 5 dakika boş kaldı (departure_timeout) ya da hiç kimse girmedi (empty_timeout).
                // Yönetici "Herkes için bitir" dediyse toplantı zaten bitmiştir: CloseAsync bir şey yapmaz.
                await meetingCloser.CloseAsync(meeting, MeetingEndReason.AutoClosed, webhookEvent.OccurredAt, cancellationToken);
                break;
        }

        return BaseResult<bool>.Success(true);
    }

    private async Task HandleJoinedAsync(Meeting meeting, LiveKitWebhookEvent webhookEvent, CancellationToken cancellationToken)
    {
        if (webhookEvent.UserId is not Guid userId)
        {
            return;
        }

        MeetingParticipant? participant = meeting.Participants.FirstOrDefault(p => p.UserId == userId);

        // GÜVENLİK: Bilet sadece içeri alınana verilir; ama bilet süresi dolmadan önce çıkarılan biri ya da biten bir
        // toplantının bileti elinde kalan biri eski biletiyle tekrar bağlanabilir. Böyle biri hemen odadan atılır.
        if (meeting.Status != MeetingStatus.Live || participant is null || participant.Status != MeetingParticipantStatus.Admitted)
        {
            logger.LogWarning("Yetkisiz bağlantı odadan atıldı. Toplantı: {MeetingId}, kişi: {UserId}", meeting.Id, userId);
            await liveKit.RemoveParticipantAsync(MeetingRoomNames.For(meeting.Id), userId, cancellationToken);
            return;
        }

        if (!MeetingConnections.MarkJoined(participant, webhookEvent.OccurredAt))
        {
            return;   // Aynı olay ikinci kez geldi
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await notifications.MeetingsChangedAsync(meeting);                 // Listelerdeki "6/10 kişi"
        await notifications.PresenceChangedAsync(meeting.CompanyId, [userId]);   // Ofiste "Toplantıda"
    }

    private async Task HandleLeftAsync(Meeting meeting, LiveKitWebhookEvent webhookEvent, CancellationToken cancellationToken)
    {
        if (webhookEvent.UserId is not Guid userId)
        {
            return;
        }

        MeetingParticipant? participant = meeting.Participants.FirstOrDefault(p => p.UserId == userId);
        if (participant is null || !MeetingConnections.MarkLeft(participant, webhookEvent.OccurredAt))
        {
            return;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await notifications.MeetingsChangedAsync(meeting);
        await notifications.PresenceChangedAsync(meeting.CompanyId, [userId]);   // Eski durumuna döner
    }
}