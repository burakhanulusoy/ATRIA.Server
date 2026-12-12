using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Leaves.Queries;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Application.Features.Leaves.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Enums;
using AutoMapper;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Handlers;

// "İzin onayları" takvimi: satırlar kişiler, sütunlar ayın günleri, her izin bir çubuk.
// Kapsam: İK ve müdür bütün şirketi (departman filtresiyle) görür; departman yöneticisi SADECE kendi departmanını.
public class GetLeaveCalendarHandler(
    ILeaveReadService leaveReadService,
    LeaveApproverResolver approverResolver,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<GetLeaveCalendarQuery, BaseResult<LeaveCalendarResult>>
{
    private static readonly LeaveStatus[] CalendarStatuses =
        [LeaveStatus.Approved, LeaveStatus.PendingManager, LeaveStatus.PendingHumanResources];

    public async Task<BaseResult<LeaveCalendarResult>> Handle(GetLeaveCalendarQuery request, CancellationToken cancellationToken)
    {
        Guid userId = currentUser.UserId!.Value;
        Guid companyId = currentUser.CompanyId!.Value;

        LeaveApproverDirectory directory = await approverResolver.LoadAsync(companyId);

        // ---------- 1) KAPSAM: hangi departman(lar)? ----------
        Guid? departmentId;

        if (currentUser.IsInRole(RoleNames.HumanResources) || currentUser.IsInRole(RoleNames.Manager))
        {
            departmentId = request.DepartmentId;   // Boşsa bütün şirket
        }
        else
        {
            // Departman yöneticisi: filtre ne gelirse gelsin kendi departmanına kilitli
            departmentId = directory.GetManagedDepartmentId(userId);

            if (departmentId is null)
            {
                return BaseResult<LeaveCalendarResult>.Forbidden("İzin takvimini sadece departman yöneticileri ve İK görebilir.");
            }
        }

        // ---------- 2) VERİ ----------
        var monthStart = new DateOnly(request.Year, request.Month, 1);
        DateOnly monthEnd = monthStart.AddMonths(1).AddDays(-1);

        IReadOnlyList<CalendarPersonRow> people = await leaveReadService.GetCalendarPeopleAsync(companyId, departmentId, cancellationToken);
        IReadOnlyList<LeaveRow> leaves = await leaveReadService.GetLeavesAsync(CalendarStatuses, monthStart, monthEnd, departmentId, cancellationToken);

        // ---------- 3) ÇUBUKLAR: senin onayını mı bekliyor? ----------
        var bars = new List<CalendarLeaveResult>();

        foreach (LeaveRow row in leaves)
        {
            CalendarLeaveResult bar = mapper.Map<CalendarLeaveResult>(row);
            bar.WaitingForMe = directory.IsApprover(userId, row.Status, row.UserId, row.DepartmentId);
            bars.Add(bar);
        }

        var result = new LeaveCalendarResult
        {
            Year = request.Year,
            Month = request.Month,
            People = mapper.Map<List<CalendarPersonResult>>(people),
            Leaves = bars,
            Days = CountPerDay(leaves, monthStart, monthEnd)
        };

        return BaseResult<LeaveCalendarResult>.Success(result);
    }

    // Ayın her günü için izinli (onaylı) ve onay bekleyen KİŞİ sayısı. Yarım gün de bir kişi sayılır.
    private static List<CalendarDayResult> CountPerDay(IReadOnlyList<LeaveRow> leaves, DateOnly monthStart, DateOnly monthEnd)
    {
        var days = new List<CalendarDayResult>();

        for (DateOnly day = monthStart; day <= monthEnd; day = day.AddDays(1))
        {
            List<LeaveRow> onThisDay = leaves.Where(l => l.StartDate <= day && l.EndDate >= day).ToList();

            int approved = onThisDay.Where(l => l.Status == LeaveStatus.Approved).Select(l => l.UserId).Distinct().Count();
            int pending = onThisDay.Where(l => l.Status != LeaveStatus.Approved).Select(l => l.UserId).Distinct().Count();

            days.Add(new CalendarDayResult(day, approved, pending));
        }

        return days;
    }
}