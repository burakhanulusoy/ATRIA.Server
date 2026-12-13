using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.WorkTasks.Queries;
using ATRIA.Application.Features.WorkTasks.Results;
using MediatR;

namespace ATRIA.Application.Features.WorkTasks.Handlers;

public class GetMyTaskSummaryHandler(
    IWorkTaskReadService taskReadService,
    ICurrentUserService currentUser) : IRequestHandler<GetMyTaskSummaryQuery, BaseResult<WorkTaskSummaryResult>>
{
    public async Task<BaseResult<WorkTaskSummaryResult>> Handle(GetMyTaskSummaryQuery request, CancellationToken cancellationToken)
    {
        WorkTaskCounts counts = await taskReadService.GetUserTaskCountsAsync(
            currentUser.UserId!.Value, AppTimeZone.TodayInTurkey(), cancellationToken);

        return BaseResult<WorkTaskSummaryResult>.Success(new WorkTaskSummaryResult
        {
            ToDo = counts.ToDo,
            AwaitingApproval = counts.AwaitingApproval,
            Overdue = counts.Overdue,
            Done = counts.Done,
            Total = counts.ToDo + counts.AwaitingApproval + counts.Overdue + counts.Done
        });
    }
}