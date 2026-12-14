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

// "Herkes için bitir": toplantı hemen biter, 5 dakika beklenmez.
// Sıra: ÖNCE kayıt (bitti), SONRA LiveKit odası kapatılır. Böylece odanın kapanmasıyla gelen "ayrıldı" ve
// "oda kapandı" webhook'ları bitmiş bir toplantıya denk gelir ve etkisiz kalır.
public class EndMeetingHandler(
    MeetingAccessService meetingAccess,
    MeetingCloser meetingCloser,
    IRepository<WorkTask> taskRepository,
    ILiveKitService liveKit,
    ILogger<EndMeetingHandler> logger) : IRequestHandler<EndMeetingCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(EndMeetingCommand request, CancellationToken cancellationToken)
    {
        MeetingAccess access = await meetingAccess.ForOwnerAsync(request.MeetingId);
        if (!access.IsAllowed)
        {
            return access.ToFailure<bool>();
        }
        // Yanıt bekleyen ya da reddedilen görev veya cevaplanmamış iptal isteği varken toplantı bitirilemez (proje kuralı):
        // yönetici kişiye tekrar sorar, görevi başkasına verir ya da kaldırır.
        bool hasUnsettledTasks = await taskRepository.AnyAsync(t =>
            t.MeetingId == access.Meeting.Id
            && (t.MeetingState == MeetingTaskState.Pending
                || t.MeetingState == MeetingTaskState.Rejected
                || (t.MeetingState == MeetingTaskState.Accepted && t.CancelRequestReason != null)));
        if (hasUnsettledTasks)
        {
            return BaseResult<bool>.Conflict("Yanıt bekleyen, reddedilen ya da iptal isteği olan görevler var. Önce kişiye tekrar sorun, görevi başkasına verin ya da kaldırın.");
        }


        await meetingCloser.CloseAsync(access.Meeting, MeetingEndReason.EndedByOwner, DateTime.UtcNow, cancellationToken);

        // LiveKit'e ulaşılamazsa toplantı yine bitmiştir: ekranlar SignalR'daki "MeetingEnded" ile odadan kendileri çıkar.
        try
        {
            await liveKit.DeleteRoomAsync(MeetingRoomNames.For(access.Meeting.Id), cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Biten toplantının LiveKit odası kapatılamadı. Toplantı: {MeetingId}", access.Meeting.Id);
        }

        return BaseResult<bool>.Success(true);
    }
}