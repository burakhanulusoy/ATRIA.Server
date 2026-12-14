using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Meetings.Commands;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Handlers;

// Görevi kaldır (sadece yönetici, toplantı sürerken). Bekleyen, kabul edilmiş ya da reddedilmiş görev kaldırılabilir:
// toplantı ortasında göreve gerek kalmayabilir. Silinmez, tutanakta "kaldırıldı" olarak kalır.
public class WithdrawMeetingTaskHandler(
    MeetingAccessService meetingAccess,
    IRepository<WorkTask> taskRepository,
    WorkTaskHistoryWriter history,
    MeetingNotificationService notifications,
    IUnitOfWork unitOfWork) : IRequestHandler<WithdrawMeetingTaskCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(WithdrawMeetingTaskCommand request, CancellationToken cancellationToken)
    {
        MeetingAccess access = await meetingAccess.ForOwnerAsync(request.MeetingId);
        if (!access.IsAllowed)
        {
            return access.ToFailure<bool>();
        }

        WorkTask? task = await taskRepository.GetFirstAsync(t => t.Id == request.TaskId && t.MeetingId == access.Meeting.Id);
        if (task is null || !MeetingTaskRules.IsOpen(task))
        {
            return BaseResult<bool>.NotFound("Görev bulunamadı.");
        }

        task.MeetingState = MeetingTaskState.Withdrawn;
        task.CancelRequestReason = null;
        history.Record(task, WorkTaskAction.Withdrawn, access.Viewer);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await notifications.TasksChangedAsync(access.Meeting);

        return BaseResult<bool>.Success(true);
    }
}