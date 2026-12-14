using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Calls.Helpers;
using ATRIA.Application.Features.Calls.Services;
using ATRIA.Application.Features.Meetings.Commands;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.Meetings.Handlers;

// LiveKit olaylarının işlendiği TEK yer: toplantının canlı durumu bu olaylarla veritabanına yazılır.
//   participant_joined -> kişi odaya bağlandı (IsConnected, giriş saati, "Toplantıda" durumu)
//   participant_left   -> kişi ayrıldı (bağlı kaldığı süre eklenir, durumu eski hâline döner);
//                         ayrılan yöneticiyse 60 saniye sonra "döndü mü?" işi zamanlanır (MeetingOwnerReturnJob)
//   room_finished      -> oda 5 dakika boş kaldı: toplantı otomatik kapanır (MeetingCloser)
// Webhook kaçarsa (API kapalıydı) MeetingReconcileJob 10 dakikada bir veritabanını LiveKit'le eşitler.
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
    IMeetingJobScheduler jobScheduler,
        CallWebhookProcessor callWebhookProcessor,
    IUnitOfWork unitOfWork,
    ILogger<ProcessLiveKitWebhookHandler> logger) : IRequestHandler<ProcessLiveKitWebhookCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(ProcessLiveKitWebhookCommand request, CancellationToken cancellationToken)
    {
        LiveKitWebhookEvent webhookEvent = request.Event;
        logger.LogInformation("LiveKit olayı: {EventType}, oda: {RoomName}, kişi: {UserId}",
            webhookEvent.EventType, webhookEvent.RoomName, webhookEvent.UserId);



        // Birebir arama odası: ayrı işleyici
        if (CallRoomNames.TryParse(webhookEvent.RoomName, out Guid callId))
        {
            await callWebhookProcessor.HandleAsync(callId, webhookEvent, cancellationToken);
            return BaseResult<bool>.Success(true);
        }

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

        // Zaten bağlı: aynı kişi ikinci bir bağlantıyla geldi (yeni sekme, sayfa yenileme) ya da aynı olay tekrar geldi.
        // Geçerli bağlantı artık bu; eskisinin geç gelecek "ayrıldı" olayı numarası tutmadığı için yok sayılacak.
        if (participant.IsConnected)
        {
            if (webhookEvent.ParticipantSid is not null && participant.LiveKitSessionId != webhookEvent.ParticipantSid)
            {
                participant.LiveKitSessionId = webhookEvent.ParticipantSid;
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            return;
        }

        MeetingConnections.MarkJoined(participant, webhookEvent.OccurredAt);
        participant.LiveKitSessionId = webhookEvent.ParticipantSid;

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
        if (participant is null)
        {
            return;
        }

        // Eski bir bağlantının geç gelen "ayrıldı" olayı: kişi yeni bağlantısıyla hâlâ odada
        if (webhookEvent.ParticipantSid is not null && participant.LiveKitSessionId is not null
            && participant.LiveKitSessionId != webhookEvent.ParticipantSid)
        {
            logger.LogInformation("Eski bağlantının ayrılma olayı yok sayıldı. Toplantı: {MeetingId}, kişi: {UserId}", meeting.Id, userId);
            return;
        }

        if (!MeetingConnections.MarkLeft(participant, webhookEvent.OccurredAt))
        {
            return;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await notifications.MeetingsChangedAsync(meeting);
        await notifications.PresenceChangedAsync(meeting.CompanyId, [userId]);   // Eski durumuna döner

        // Yöneticinin bağlantısı koptu ve odada başkası var: 60 saniye içinde dönmezse yöneticilik sıradakine geçer.
        // ("Sadece ayrıl" diyen yönetici bu noktaya gelmeden yöneticiliği devretmiştir: LeaveMeetingHandler.)
        bool othersInRoom = meeting.Participants.Any(p => p.UserId != userId && p.IsConnected);
        if (meeting.Status == MeetingStatus.Live && meeting.OwnerId == userId && othersInRoom)
        {
            jobScheduler.ScheduleOwnerReturnCheck(
                meeting.CompanyId, meeting.Id, userId, participant.LastLeftAt!.Value,
                TimeSpan.FromSeconds(MeetingLimits.OwnerReturnGraceSeconds));
        }
    }
}