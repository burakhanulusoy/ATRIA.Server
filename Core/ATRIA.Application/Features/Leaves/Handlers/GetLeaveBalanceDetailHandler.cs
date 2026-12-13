using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Leaves.Queries;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Application.Features.Leaves.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using AutoMapper;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Leaves.Handlers;

// Bakiye ayrıntısı: İK ve müdür herkesinkini, çalışan kendisininkini görür. Diğerlerine kişi yokmuş gibi (404).
public class GetLeaveBalanceDetailHandler(
    UserManager<AppUser> userManager,
    IRepository<LeaveBalanceAdjustment> adjustmentRepository,
    IRepository<LeaveEntitlementChange> entitlementChangeRepository,
    LeaveBalanceService balanceService,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<GetLeaveBalanceDetailQuery, BaseResult<LeaveBalanceDetailResult>>
{
    public async Task<BaseResult<LeaveBalanceDetailResult>> Handle(GetLeaveBalanceDetailQuery request, CancellationToken cancellationToken)
    {
        Guid userId = currentUser.UserId!.Value;
        Guid companyId = currentUser.CompanyId!.Value;

        AppUser? employee = await userManager.FindByIdAsync(request.UserId.ToString());

        bool canView = employee is not null
            && employee.CompanyId == companyId
            && (employee.Id == userId
                || currentUser.IsInRole(RoleNames.HumanResources)
                || currentUser.IsInRole(RoleNames.Manager));

        if (!canView)
        {
            return BaseResult<LeaveBalanceDetailResult>.NotFound("Kişi bulunamadı.");
        }

        var adjustments = await adjustmentRepository.GetWhereAsync(a => a.UserId == request.UserId && a.Year == request.Year);
        var changes = await entitlementChangeRepository.GetWhereAsync(c => c.UserId == request.UserId);

        var result = new LeaveBalanceDetailResult
        {
            Balance = await balanceService.GetAsync(request.UserId, companyId, request.Year),
            Adjustments = mapper.Map<List<LeaveBalanceAdjustmentResult>>(adjustments.OrderByDescending(a => a.CreatedAt)),
            EntitlementChanges = mapper.Map<List<LeaveEntitlementChangeResult>>(changes.OrderByDescending(c => c.CreatedAt))
        };

        return BaseResult<LeaveBalanceDetailResult>.Success(result);
    }
}