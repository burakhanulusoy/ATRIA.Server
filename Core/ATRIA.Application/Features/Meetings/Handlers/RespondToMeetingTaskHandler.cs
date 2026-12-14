using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Meetings.Commands;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Handlers;

// "Onaylıyorum / Reddet": sadece görevin sahibi, sadece yanıt bekleyen görevde. Ret gerekçesi zorunlu (validator).
// Red ve gerekçesi sadece yöneticiye ve kişinin kendisine görünür (MeetingTaskRules.ToResult).
public class RespondToMeetingTaskHandler(
    MeetingAccessService meetingAccess,
    IRepository<WorkTask> taskRepository,
    WorkTaskHistoryWriter history,
    MeetingNotificationService notifications,
    IUnitOfWork unitOfWork) : IRequestHandler<RespondToMeetingTaskCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(RespondToMeetingTaskCommand request, CancellationToken cancellationToken)
    {
        MeetingAccess access = await meetingAccess.ForParticipantAsync(request.MeetingId);
        if (!access.IsAllowed)
        {
            return access.ToFailure<bool>();
        }

        WorkTask? task = await taskRepository.GetFirstAsync(t => t.Id == request.TaskId && t.MeetingId == access.Meeting.Id);
        if (task is null || task.AssigneeId != access.Viewer.UserId)
        {
            return BaseResult<bool>.NotFound("Görev bulunamadı.");
        }

        // Yönetici bu arada düzenlediyse ya da kaldırdıysa
        if (task.MeetingState != MeetingTaskState.Pending)
        {
            return BaseResult<bool>.Conflict("Bu görev yanıt beklemiyor.");
        }

        if (request.Accept)
        {
            task.MeetingState = MeetingTaskState.Accepted;
            task.RejectionReason = null;
            history.Record(task, WorkTaskAction.Accepted, access.Viewer);
        }
        else
        {
            string reason = request.Reason!.Trim();
            task.MeetingState = MeetingTaskState.Rejected;
            task.RejectionReason = reason;
            history.Record(task, WorkTaskAction.Rejected, access.Viewer, reason);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await notifications.TasksChangedAsync(access.Meeting);

        return BaseResult<bool>.Success(true);
    }
}