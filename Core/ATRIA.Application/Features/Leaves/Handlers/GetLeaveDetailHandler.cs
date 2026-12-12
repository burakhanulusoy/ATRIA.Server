using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Leaves.Helpers;
using ATRIA.Application.Features.Leaves.Queries;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Application.Features.Leaves.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using AutoMapper;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Leaves.Handlers;

// Talep detayı. Kim görebilir?
//   Talep sahibi | İK ve müdür (hepsini) | talep sahibinin departman yöneticisi | talebin şu anki onaylayıcısı
// Diğerlerine talep yokmuş gibi görünür (404). Belgenin kendisi burada yok; ayrı endpoint, ayrı KVKK kuralı.
public class GetLeaveDetailHandler(
    UserManager<AppUser> userManager,
    IRepository<LeaveRequest> leaveRepository,
    IRepository<LeaveRequestHistory> historyRepository,
    IRepository<Department> departmentRepository,
    LeaveApproverResolver approverResolver,
    LeaveBalanceService balanceService,
    IImageStorage imageStorage,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<GetLeaveDetailQuery, BaseResult<LeaveDetailResult>>
{
    public async Task<BaseResult<LeaveDetailResult>> Handle(GetLeaveDetailQuery request, CancellationToken cancellationToken)
    {
        Guid userId = currentUser.UserId!.Value;

        LeaveRequest? leave = await leaveRepository.GetByIdAsync(request.LeaveRequestId);
        AppUser? owner = leave is null ? null : await userManager.FindByIdAsync(leave.UserId.ToString());

        if (leave is null || owner is null)
        {
            return BaseResult<LeaveDetailResult>.NotFound("İzin talebi bulunamadı.");
        }

        Department? department = owner.DepartmentId is null ? null : await departmentRepository.GetByIdAsync(owner.DepartmentId.Value);
        LeaveApproverDirectory directory = await approverResolver.LoadAsync(leave.CompanyId);

        // ---------- 1) GÖRME YETKİSİ ----------
        bool isOwner = leave.UserId == userId;
        bool isApprover = directory.IsApprover(userId, leave.Status, owner.Id, owner.DepartmentId);

        bool canView = isOwner
            || isApprover
            || currentUser.IsInRole(RoleNames.HumanResources)
            || currentUser.IsInRole(RoleNames.Manager)
            || department?.ManagerId == userId;

        if (!canView)
        {
            return BaseResult<LeaveDetailResult>.NotFound("İzin talebi bulunamadı.");
        }

        // ---------- 2) DETAY ----------
        var steps = await historyRepository.GetWhereAsync(h => h.LeaveRequestId == leave.Id);

        // ---------- 3) DÜĞMELER (kurallar iptal/kısaltma handler'larıyla aynı) ----------
        bool hasStarted = leave.StartDate <= LeaveRules.TodayInTurkey();
        bool isHumanResources = directory.GetHumanResourcesApprovers(owner.Id).Any(a => a.Id == userId);
        bool isApproved = leave.Status == LeaveStatus.Approved;

        var result = new LeaveDetailResult
        {
            Request = mapper.Map<LeaveRequestResult>(leave),
            Employee = new LeaveEmployeeResult
            {
                Id = owner.Id,
                FullName = owner.FullName,
                Title = owner.Title,
                DepartmentName = department?.Name,
                ProfilePhotoUrl = imageStorage.GetProfilePhotoUrl(owner.ProfilePhotoPath)
            },
            Steps = mapper.Map<List<LeaveStepResult>>(steps.OrderBy(h => h.CreatedAt)),
            Balance = await balanceService.GetAsync(owner.Id, leave.CompanyId, leave.StartDate.Year),

            CanDecide = isApprover,
            // Sahibi: bekleyen ya da başlamamış onaylı | İK: başlamış onaylı
            CanCancel = (isOwner && (LeaveRules.IsPending(leave.Status) || (isApproved && !hasStarted)))
                        || (isHumanResources && isApproved && hasStarted),
            // İK: başlamış ve en az iki günlük onaylı izin (tek günlük izin kısaltılamaz)
            CanShorten = isHumanResources && isApproved && hasStarted && leave.EndDate > leave.StartDate
        };

        return BaseResult<LeaveDetailResult>.Success(result);
    }
}