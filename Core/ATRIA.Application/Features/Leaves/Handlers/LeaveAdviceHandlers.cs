using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Leaves.Queries;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Application.Features.Leaves.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Leaves.Handlers;

// Sadece talebin ŞU ANKİ onaylayıcısı görür; diğerlerine talep yokmuş gibi 404
public class GetLeaveAdviceHandler(
    UserManager<AppUser> userManager,
    IRepository<LeaveRequest> leaveRepository,
    IRepository<Department> departmentRepository,
    LeaveApproverResolver approverResolver,
    LeaveAdvisor advisor,
    ICurrentUserService currentUser) : IRequestHandler<GetLeaveAdviceQuery, BaseResult<LeaveAdviceResult>>
{
    public async Task<BaseResult<LeaveAdviceResult>> Handle(GetLeaveAdviceQuery request, CancellationToken cancellationToken)
    {
        Guid userId = currentUser.UserId!.Value;

        LeaveRequest? leave = await leaveRepository.GetByIdAsync(request.LeaveRequestId);
        AppUser? owner = leave is null ? null : await userManager.FindByIdAsync(leave.UserId.ToString());
        if (leave is null || owner is null)
        {
            return NotFound();
        }

        LeaveApproverDirectory directory = await approverResolver.LoadAsync(leave.CompanyId);
        if (!directory.IsApprover(userId, leave.Status, owner.Id, owner.DepartmentId))
        {
            return NotFound();
        }

        Department? department = owner.DepartmentId is Guid departmentId ? await departmentRepository.GetByIdAsync(departmentId) : null;
        bool isDepartmentManager = directory.GetDepartmentManager(owner.Id, owner.DepartmentId)?.Id == userId;

        var viewer = new LeaveAdviceViewer(
            userId,
            isDepartmentManager,
            CanSeeTasks: isDepartmentManager || currentUser.IsInRole(RoleNames.Manager));   // İK ekibin görevlerini görmez

        return BaseResult<LeaveAdviceResult>.Success(
            await advisor.AdviseApproverAsync(leave, owner, department?.Name, viewer, cancellationToken));
    }

    private static BaseResult<LeaveAdviceResult> NotFound()
    {
        return BaseResult<LeaveAdviceResult>.NotFound("Onayınızı bekleyen izin talebi bulunamadı.");
    }
}

public class PreviewLeaveAdviceHandler(
    UserManager<AppUser> userManager,
    LeaveApproverResolver approverResolver,
    LeaveAdvisor advisor,
    ICurrentUserService currentUser) : IRequestHandler<PreviewLeaveAdviceQuery, BaseResult<LeaveAdviceResult>>
{
    public async Task<BaseResult<LeaveAdviceResult>> Handle(PreviewLeaveAdviceQuery request, CancellationToken cancellationToken)
    {
        AppUser user = (await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString()))!;
        string? managerName = (await approverResolver.GetDepartmentManagerAsync(user))?.FullName;

        return BaseResult<LeaveAdviceResult>.Success(
            await advisor.AdviseRequesterAsync(user, managerName, request.StartDate, request.EndDate, cancellationToken));
    }
}