using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Leaves.Queries;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Application.Features.Leaves.Services;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Handlers;

public class GetMyLeaveBalanceHandler(
    LeaveBalanceService balanceService,
    ICurrentUserService currentUser) : IRequestHandler<GetMyLeaveBalanceQuery, BaseResult<LeaveBalanceResult>>
{
    public async Task<BaseResult<LeaveBalanceResult>> Handle(GetMyLeaveBalanceQuery request, CancellationToken cancellationToken)
    {
        LeaveBalanceResult balance = await balanceService.GetAsync(currentUser.UserId!.Value, currentUser.CompanyId!.Value, request.Year);
        return BaseResult<LeaveBalanceResult>.Success(balance);
    }
}