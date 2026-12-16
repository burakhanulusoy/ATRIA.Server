using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Reports.Helpers;
using ATRIA.Application.Features.Reports.Queries;
using ATRIA.Application.Features.Reports.Results;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.Reports.Handlers;

// Ham kayıtlardan anlık hesaplanır (özet tablosu dünden öncesi için). Gece özetiyle AYNI hesap (ActivityTimelineBuilder).
// Canlı yayın yok: Angular dakikada bir yeniden ister.
public class GetMyTodayActivityHandler(
    ICurrentUserService currentUser,
    IRepository<Company> companyRepository,
    IReportReadService reportReadService) : IRequestHandler<GetMyTodayActivityQuery, BaseResult<TodayActivityResult>>
{
    public async Task<BaseResult<TodayActivityResult>> Handle(GetMyTodayActivityQuery request, CancellationToken cancellationToken)
    {
        Guid userId = currentUser.UserId!.Value;
        Guid companyId = currentUser.CompanyId!.Value;

        Company? company = await companyRepository.GetByIdAsync(companyId);
        if (company is null)
        {
            return BaseResult<TodayActivityResult>.NotFound("Şirket bulunamadı.");
        }

        DateOnly today = AppTimeZone.TodayInTurkey();
        DateTime nowUtc = DateTime.UtcNow;

        // Bugün kişi için mesai var mı? (çalışma günü, tatil, arife, izin)
        HolidayDay? holiday = await reportReadService.GetHolidayAsync(companyId, today, cancellationToken);
        IReadOnlyList<UserLeaveDay> leaves = await reportReadService.GetApprovedLeavesAsync(companyId, [userId], today, cancellationToken);
        ReportWorkDay day = ReportWorkDayRules.ForUser(
            ReportWorkDayRules.ForCompany(company, today, holiday),
            ReportWorkDayRules.MergeLeaves(userId, leaves));

        var result = new TodayActivityResult
        {
            Date = today,
            IsWorkDay = day.IsWorkDay,
            DayOffReason = day.OffReason,
            HolidayName = day.HolidayName
        };

        if (!day.IsWorkDay)
        {
            return BaseResult<TodayActivityResult>.Success(result);
        }

        result.WorkStart = day.Start;
        result.WorkEnd = day.End;
        result.LunchStart = day.LunchStart;
        result.LunchEnd = day.LunchEnd;
        result.PlannedWorkSeconds = day.PlannedSeconds;

        // Mesai başından şu ana kadar (mesai bittiyse mesai sonuna kadar)
        DateTime fromUtc = day.StartUtc;
        DateTime toUtc = day.EndUtc < nowUtc ? day.EndUtc : nowUtc;
        if (toUtc <= fromUtc)
        {
            return BaseResult<TodayActivityResult>.Success(result);   // Mesai henüz başlamadı
        }

        IReadOnlyList<ActivityEventRow> events = await reportReadService.GetActivityEventsAsync(companyId, [userId], fromUtc, toUtc, cancellationToken);
        IReadOnlyList<PresenceInterval> meetings = await reportReadService.GetMeetingIntervalsAsync(companyId, [userId], fromUtc, toUtc, nowUtc, cancellationToken);
        IReadOnlyList<PresenceInterval> calls = await reportReadService.GetCallIntervalsAsync(companyId, [userId], fromUtc, toUtc, nowUtc, cancellationToken);

        ActivityTimeline timeline = ActivityTimelineBuilder.Build(fromUtc, toUtc, events, meetings, calls, day.LunchUtc);

        result.Segments = timeline.Segments
            .Select(s => new ActivitySegmentResult
            {
                State = s.State,
                Label = s.Label,
                StartAt = s.StartAt,
                EndAt = s.EndAt,
                Seconds = (int)Math.Round((s.EndAt - s.StartAt).TotalSeconds)
            })
            .ToList();

        result.Totals = new ActivityTotalsResult
        {
            OnlineSeconds = timeline.OnlineSeconds,
            ActiveSeconds = timeline.ActiveSeconds,
            AwaySeconds = timeline.AwaySeconds,
            MeetingSeconds = timeline.MeetingSeconds,
            CallSeconds = timeline.CallSeconds,
            FirstOnlineAt = timeline.FirstOnlineAt
        };

        return BaseResult<TodayActivityResult>.Success(result);
    }
}