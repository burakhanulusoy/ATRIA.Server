using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Meetings.Commands;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Handlers;

// İptal isteğine yöneticinin kararı.
//   Kabul: görev "kişinin isteğiyle kaldırıldı" (Withdrawn; geçmişte CancelApproved)
//   Red:   görev kabul edilmiş olarak kişide kalır
public class DecideMeetingTaskCancelHandler(
    MeetingAccessService meetingAccess,
    IRepository<WorkTask> taskRepository,
    WorkTaskHistoryWriter history,
    MeetingNotificationService notifications,
    IUnitOfWork unitOfWork) : IRequestHandler<DecideMeetingTaskCancelCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(DecideMeetingTaskCancelCommand request, CancellationToken cancellationToken)
    {
        MeetingAccess access = await meetingAccess.ForOwnerAsync(request.MeetingId);
        if (!access.IsAllowed)
        {
            return access.ToFailure<bool>();
        }

        WorkTask? task = await taskRepository.GetFirstAsync(t => t.Id == request.TaskId && t.MeetingId == access.Meeting.Id);
        if (task is null || task.MeetingState != MeetingTaskState.Accepted || task.CancelRequestReason is null)
        {
            return BaseResult<bool>.Conflict("Bu görev için yanıt bekleyen bir iptal isteği yok.");
        }

        task.CancelRequestReason = null;
        if (request.Approve)
        {
            task.MeetingState = MeetingTaskState.Withdrawn;
            history.Record(task, WorkTaskAction.CancelApproved, access.Viewer);
        }
        else
        {
            history.Record(task, WorkTaskAction.CancelDeclined, access.Viewer);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await notifications.TasksChangedAsync(access.Meeting);

        return BaseResult<bool>.Success(true);
    }
}