using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Leaves.Queries;
using ATRIA.Application.Features.Leaves.Results;
using AutoMapper;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Handlers;

public class GetMyLeavesHandler(
    ILeaveReadService leaveReadService,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<GetMyLeavesQuery, BaseResult<PagedResult<LeaveRequestResult>>>
{
    private const int PageSize = 10;   // Tasarım: 10'arlı sayfalama

    public async Task<BaseResult<PagedResult<LeaveRequestResult>>> Handle(GetMyLeavesQuery request, CancellationToken cancellationToken)
    {
        int page = request.Page ?? 1;
        var filter = new LeaveListFilter(request.Year, request.Type, request.Status);

        var (rows, totalCount) = await leaveReadService.GetUserLeavesPageAsync(currentUser.UserId!.Value, filter, page, PageSize, cancellationToken);

        var result = new PagedResult<LeaveRequestResult>
        {
            Items = mapper.Map<List<LeaveRequestResult>>(rows),
            TotalCount = totalCount,
            Page = page,
            PageSize = PageSize
        };

        return BaseResult<PagedResult<LeaveRequestResult>>.Success(result);
    }
}