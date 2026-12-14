using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Meetings.Commands;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Handlers;

// "İptal iste": kişi kabul ettiği görevden vazgeçmek isterse gerekçeyle yöneticiye sorar.
// Yanıt bekleyen iptal isteği varken toplantı bitirilemez (EndMeetingHandler); otomatik kapanmada istek geçersiz olur.
public class RequestMeetingTaskCancelHandler(
    MeetingAccessService meetingAccess,
    IRepository<WorkTask> taskRepository,
    WorkTaskHistoryWriter history,
    MeetingNotificationService notifications,
    IUnitOfWork unitOfWork) : IRequestHandler<RequestMeetingTaskCancelCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(RequestMeetingTaskCancelCommand request, CancellationToken cancellationToken)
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

        // Yöneticinin kendi görevi: isteğe gerek yok, kendisi kaldırır
        if (MeetingPolicy.CanManage(access.Meeting, access.Viewer))
        {
            return BaseResult<bool>.Fail("Toplantının yöneticisi olarak görevi kendiniz kaldırabilirsiniz.");
        }

        if (task.MeetingState != MeetingTaskState.Accepted)
        {
            return BaseResult<bool>.Conflict("Sadece kabul ettiğiniz bir görevin iptalini isteyebilirsiniz.");
        }

        if (task.CancelRequestReason is not null)
        {
            return BaseResult<bool>.Conflict("Bu görev için yanıt bekleyen bir iptal isteğiniz var.");
        }

        string reason = request.Reason.Trim();
        task.CancelRequestReason = reason;
        history.Record(task, WorkTaskAction.CancelRequested, access.Viewer, reason);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await notifications.TasksChangedAsync(access.Meeting);

        return BaseResult<bool>.Success(true);
    }
}