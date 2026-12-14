using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Meetings.Commands;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Handlers;

// Toplantıda görev verme (sadece yönetici). Görev toplantı bitene kadar sadece toplantının görev listesinde durur;
// kişinin ekranına "Onaylıyorum / Reddet" penceresi gelir. Yönetici kendine verirse doğrudan kabul sayılır.
public class AssignMeetingTaskHandler(
    MeetingAccessService meetingAccess,
    IRepository<WorkTask> taskRepository,
    IRepository<CompanyHoliday> holidayRepository,
    WorkTaskHistoryWriter history,
    MeetingNotificationService notifications,
    IUnitOfWork unitOfWork) : IRequestHandler<AssignMeetingTaskCommand, BaseResult<Guid>>
{
    public async Task<BaseResult<Guid>> Handle(AssignMeetingTaskCommand request, CancellationToken cancellationToken)
    {
        MeetingAccess access = await meetingAccess.ForOwnerAsync(request.MeetingId);
        if (!access.IsAllowed)
        {
            return access.ToFailure<Guid>();
        }

        Meeting meeting = access.Meeting;

        if (meeting.Type == MeetingType.Secret)
        {
            return BaseResult<Guid>.Conflict("Gizli toplantıda görev verilemez.");
        }

        if (!MeetingTaskRules.CanBeAssignedTo(meeting, request.AssigneeId, access.Viewer.UserId))
        {
            return BaseResult<Guid>.Conflict("Görev sadece şu an odada olan birine verilebilir.");
        }

        // Bitiş: verilmediyse 5 iş günü sonrası (hafta sonu ve tatiller atlanır; 40 günlük tatil listesi yeterli)
        DateOnly dueDate;
        if (request.DueDate is DateOnly chosen)
        {
            dueDate = chosen;
        }
        else
        {
            DateOnly today = AppTimeZone.TodayInTurkey();
            List<CompanyHoliday> holidays = await holidayRepository.GetWhereAsync(h => h.Date > today && h.Date <= today.AddDays(40));
            dueDate = MeetingTaskRules.DefaultDueDate(today, holidays.ToDictionary(h => h.Date));
        }

        bool isSelf = request.AssigneeId == access.Viewer.UserId;

        var task = new WorkTask
        {
            CompanyId = meeting.CompanyId,
            Kind = WorkTaskKind.Meeting,
            MeetingId = meeting.Id,
            AssigneeId = request.AssigneeId,
            AssignedById = access.Viewer.UserId,
            Title = request.Title.Trim(),
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            DueDate = dueDate,
            Status = WorkTaskStatus.ToDo,
            MeetingState = isSelf ? MeetingTaskState.Accepted : MeetingTaskState.Pending
        };
        taskRepository.Add(task);

        history.Record(task, WorkTaskAction.Assigned, access.Viewer);
        if (isSelf)
        {
            history.Record(task, WorkTaskAction.Accepted, access.Viewer, "Kendine verdi");
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await notifications.TasksChangedAsync(meeting);

        return BaseResult<Guid>.Success(task.Id);
    }
}