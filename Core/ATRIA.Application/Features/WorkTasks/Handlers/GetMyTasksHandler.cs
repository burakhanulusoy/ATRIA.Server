using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.WorkTasks.Queries;
using ATRIA.Application.Features.WorkTasks.Results;
using AutoMapper;
using MediatR;

namespace ATRIA.Application.Features.WorkTasks.Handlers;

public class GetMyTasksHandler(
    IWorkTaskReadService taskReadService,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<GetMyTasksQuery, BaseResult<PagedResult<WorkTaskResult>>>
{
    private const int PageSize = 10;   // Tasarım: 10'arlı sayfalama

    public async Task<BaseResult<PagedResult<WorkTaskResult>>> Handle(GetMyTasksQuery request, CancellationToken cancellationToken)
    {
        int page = request.Page ?? 1;

        var (tasks, totalCount) = await taskReadService.GetUserTasksPageAsync(
            currentUser.UserId!.Value, request.Filter, AppTimeZone.TodayInTurkey(), page, PageSize, cancellationToken);

        var result = new PagedResult<WorkTaskResult>
        {
            Items = mapper.Map<List<WorkTaskResult>>(tasks),
            TotalCount = totalCount,
            Page = page,
            PageSize = PageSize
        };

        return BaseResult<PagedResult<WorkTaskResult>>.Success(result);
    }
}