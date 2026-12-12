using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Leaves.Queries;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using AutoMapper;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Leaves.Handlers;

// "İzinlerim" takvimi: kendi izinleri (yeşil onaylı, sarı çizgili bekleyen) + departmandan izinliler (pembe, isimli).
// KVKK: iş arkadaşlarının sadece ONAYLI izinleri, sadece ad ve tarih (tür ve açıklama yok).
public class GetMyLeaveCalendarHandler(
    UserManager<AppUser> userManager,
    IRepository<LeaveRequest> leaveRepository,
    ILeaveReadService leaveReadService,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<GetMyLeaveCalendarQuery, BaseResult<MyLeaveCalendarResult>>
{
    public async Task<BaseResult<MyLeaveCalendarResult>> Handle(GetMyLeaveCalendarQuery request, CancellationToken cancellationToken)
    {
        Guid userId = currentUser.UserId!.Value;
        var monthStart = new DateOnly(request.Year, request.Month, 1);
        DateOnly monthEnd = monthStart.AddMonths(1).AddDays(-1);

        // Kendi izinleri: bu ayla kesişen bekleyen ve onaylılar
        var myLeaves = await leaveRepository.GetWhereAsync(l =>
            l.UserId == userId
            && l.StartDate <= monthEnd && l.EndDate >= monthStart
            && (l.Status == LeaveStatus.Approved || l.Status == LeaveStatus.PendingManager || l.Status == LeaveStatus.PendingHumanResources));

        var result = new MyLeaveCalendarResult
        {
            MyLeaves = mapper.Map<List<LeaveRequestResult>>(myLeaves.OrderBy(l => l.StartDate))
        };

        // Departmandan izinliler (departmanı yoksa boş kalır)
        AppUser? user = await userManager.FindByIdAsync(userId.ToString());

        if (user?.DepartmentId is not null)
        {
            IReadOnlyList<LeaveRow> teamRows = await leaveReadService.GetLeavesAsync(
                [LeaveStatus.Approved], monthStart, monthEnd, user.DepartmentId, cancellationToken);

            result.TeamLeaves = teamRows
                .Where(r => r.UserId != userId)
                .Select(r => new TeamLeaveResult(r.UserId, $"{r.FirstName} {r.LastName}", r.StartDate, r.EndDate, r.HalfDay))
                .ToList();
        }

        return BaseResult<MyLeaveCalendarResult>.Success(result);
    }
}