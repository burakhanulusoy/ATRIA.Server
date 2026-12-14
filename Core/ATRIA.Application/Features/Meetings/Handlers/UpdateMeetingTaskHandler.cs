using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Meetings.Commands;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Handlers;

// Görevi düzenle ya da başkasına ver (sadece yönetici, toplantı sürerken).
// Bir şey değişirse görev TEKRAR onaya düşer: kişi değişmiş hâlini onaylamalı (yöneticinin kendi görevi hariç).
// Reddedilmiş görev hiçbir şey değiştirilmeden gönderilirse "tekrar sor" demektir: yine onaya düşer.
public class UpdateMeetingTaskHandler(
    MeetingAccessService meetingAccess,
    IRepository<WorkTask> taskRepository,
    WorkTaskHistoryWriter history,
    MeetingNotificationService notifications,
    IUnitOfWork unitOfWork) : IRequestHandler<UpdateMeetingTaskCommand, BaseResult<Guid>>
{
    public async Task<BaseResult<Guid>> Handle(UpdateMeetingTaskCommand request, CancellationToken cancellationToken)
    {
        MeetingAccess access = await meetingAccess.ForOwnerAsync(request.MeetingId);
        if (!access.IsAllowed)
        {
            return access.ToFailure<Guid>();
        }

        WorkTask? task = await taskRepository.GetFirstAsync(t => t.Id == request.TaskId && t.MeetingId == access.Meeting.Id);
        if (task is null || !MeetingTaskRules.IsOpen(task))
        {
            return BaseResult<Guid>.NotFound("Görev bulunamadı.");
        }

        bool reassigned = request.AssigneeId != task.AssigneeId;
        if (reassigned && !MeetingTaskRules.CanBeAssignedTo(access.Meeting, request.AssigneeId, access.Viewer.UserId))
        {
            return BaseResult<Guid>.Conflict("Görev sadece şu an odada olan birine verilebilir.");
        }

        string title = request.Title.Trim();
        string? note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        bool contentChanged = title != task.Title || note != task.Note || request.DueDate != task.DueDate;
        bool askAgain = task.MeetingState == MeetingTaskState.Rejected;

        if (!reassigned && !contentChanged && !askAgain)
        {
            return BaseResult<Guid>.Success(task.Id);   // Değişen bir şey yok
        }

        task.AssigneeId = request.AssigneeId;
        task.Title = title;
        task.Note = note;
        task.DueDate = request.DueDate;
        task.RejectionReason = null;
        task.CancelRequestReason = null;

        bool isSelf = task.AssigneeId == access.Viewer.UserId;
        task.MeetingState = isSelf ? MeetingTaskState.Accepted : MeetingTaskState.Pending;

        if (reassigned)
        {
            history.Record(task, WorkTaskAction.Reassigned, access.Viewer);
        }
        else
        {
            history.Record(task, WorkTaskAction.Edited, access.Viewer, contentChanged ? null : "Tekrar soruldu");
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await notifications.TasksChangedAsync(access.Meeting);

        return BaseResult<Guid>.Success(task.Id);
    }
}