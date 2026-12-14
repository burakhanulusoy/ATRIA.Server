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

// Kişiyi toplantıdan çıkar: içerideki ya da davetli biri. (Bekleme odasındaki için "Reddet" var.)
// Çıkarılan kişi katılma isteği gönderemez ve "Katıl" 403 döner; yönetici yeniden davet ederse dönebilir.
// Eski biletiyle LiveKit'e tekrar bağlanmaya çalışırsa webhook onu odadan atar (ProcessLiveKitWebhookHandler).
public class RemoveParticipantHandler(
    MeetingAccessService meetingAccess,
    ILiveKitService liveKit,
    IRepository<WorkTask> taskRepository,
    WorkTaskHistoryWriter history,
    MeetingNotificationService notifications,
    IUnitOfWork unitOfWork,
    ILogger<RemoveParticipantHandler> logger) : IRequestHandler<RemoveParticipantCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(RemoveParticipantCommand request, CancellationToken cancellationToken)
    {
        MeetingAccess access = await meetingAccess.ForOwnerAsync(request.MeetingId);
        if (!access.IsAllowed)
        {
            return access.ToFailure<bool>();
        }

        if (request.UserId == access.Viewer.UserId)
        {
            return BaseResult<bool>.Fail("Kendinizi çıkaramazsınız. Toplantıdan ayrılabilir ya da herkes için bitirebilirsiniz.");
        }

        MeetingParticipant? target = access.Meeting.Participants.FirstOrDefault(p => p.UserId == request.UserId);
        if (target is null
            || (target.Status != MeetingParticipantStatus.Admitted && target.Status != MeetingParticipantStatus.Invited))
        {
            return BaseResult<bool>.Conflict("Bu kişi toplantıda ya da davetliler arasında değil.");
        }

        target.Status = MeetingParticipantStatus.Removed;


        // Çıkarılan kişinin yanıt bekleyen ve reddettiği görevler kaldırılır (artık cevap veremez).
        // Kabul ettiği görevler kalır: toplantı bitince kendisine düşer; yönetici isterse ayrıca kaldırır.
        List<WorkTask> unansweredTasks = await taskRepository.GetWhereAsync(t =>
            t.MeetingId == access.Meeting.Id
            && t.AssigneeId == request.UserId
            && (t.MeetingState == MeetingTaskState.Pending || t.MeetingState == MeetingTaskState.Rejected));
        foreach (WorkTask task in unansweredTasks)
        {
            task.MeetingState = MeetingTaskState.Withdrawn;
            taskRepository.Update(task);   // Takip edilmeyen kayıt (GetWhereAsync): güncelleme açıkça bildirilir
            history.Record(task, WorkTaskAction.Withdrawn, access.Viewer, "Kişi toplantıdan çıkarıldı");
        }


        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Odadaysa bağlantısı kesilir. Ayrılma kaydı (süre) her zamanki gibi LiveKit'in "ayrıldı" webhook'uyla yazılır.
        if (target.IsConnected)
        {
            try
            {
                await liveKit.RemoveParticipantAsync(MeetingRoomNames.For(access.Meeting.Id), request.UserId, cancellationToken);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Çıkarılan kişi LiveKit odasından atılamadı. Toplantı: {MeetingId}, kişi: {UserId}",
                    access.Meeting.Id, request.UserId);
            }
        }

        await notifications.RemovedAsync(access.Meeting, request.UserId);
        // Gizli toplantı: çıkarılan kişinin listesinden de düşsün (artık davetli değil)
        await notifications.MeetingsChangedAsync(access.Meeting, [request.UserId]);

        if (unansweredTasks.Count > 0)
        {
            await notifications.TasksChangedAsync(access.Meeting);
        }

        return BaseResult<bool>.Success(true);
    }
}