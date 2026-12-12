using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Leaves.Helpers;
using ATRIA.Application.Features.Leaves.Queries;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using AutoMapper;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Handlers;

// "İzinlerim" sağ paneli: sadece önemli olanlar, her grupta en fazla 3 kart.
// Bir kişinin talepleri az olduğu için sayfalama yok; üç grup tek sorguyla gelir ve bellekte ayrılır.
public class GetMyLeaveSummaryHandler(
    IRepository<LeaveRequest> leaveRepository,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<GetMyLeaveSummaryQuery, BaseResult<LeaveSummaryResult>>
{
    private const int CardsPerGroup = 3;
    private const int RejectedDays = 30;

    public async Task<BaseResult<LeaveSummaryResult>> Handle(GetMyLeaveSummaryQuery request, CancellationToken cancellationToken)
    {
        Guid userId = currentUser.UserId!.Value;
        DateOnly today = LeaveRules.TodayInTurkey();
        DateTime rejectedSince = DateTime.UtcNow.AddDays(-RejectedDays);

        // Tek sorgu: bekleyenler + bitmemiş onaylılar + son 30 günde reddedilenler.
        // Reddedilme zamanı = talebin son güncellenme zamanı (UpdatedAt); ret talebe yapılan son değişikliktir.
        var leaves = await leaveRepository.GetWhereAsync(l =>
            l.UserId == userId
            && (l.Status == LeaveStatus.PendingManager
                || l.Status == LeaveStatus.PendingHumanResources
                || (l.Status == LeaveStatus.Approved && l.EndDate >= today)
                || (l.Status == LeaveStatus.Rejected && l.UpdatedAt >= rejectedSince)));

        var result = new LeaveSummaryResult
        {
            Pending = BuildGroup(leaves.Where(l => LeaveRules.IsPending(l.Status)).OrderBy(l => l.StartDate)),
            Upcoming = BuildGroup(leaves.Where(l => l.Status == LeaveStatus.Approved).OrderBy(l => l.StartDate)),
            RecentlyRejected = BuildGroup(leaves.Where(l => l.Status == LeaveStatus.Rejected).OrderByDescending(l => l.UpdatedAt))
        };

        return BaseResult<LeaveSummaryResult>.Success(result);
    }

    // İlk 3 kart + toplam sayı (Angular "+N talep daha" yazar)
    private LeaveSummaryGroup BuildGroup(IEnumerable<LeaveRequest> leaves)
    {
        List<LeaveRequest> all = leaves.ToList();

        return new LeaveSummaryGroup
        {
            Items = mapper.Map<List<LeaveRequestResult>>(all.Take(CardsPerGroup)),
            TotalCount = all.Count
        };
    }
}