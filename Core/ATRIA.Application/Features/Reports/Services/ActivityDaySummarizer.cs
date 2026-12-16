using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Reports.Helpers;
using ATRIA.Domain.Entities;

namespace ATRIA.Application.Features.Reports.Services;

// Bir şirketin bir gününü özetler: o gün mesai içinde çevrimiçi olan herkese bir ActivityDailySummary satırı.
// Gece işi (ActivitySummaryJob) çağırır. Aynı gün tekrar özetlenirse eski satırlar silinip yenileri yazılır.
public class ActivityDaySummarizer(
    IReportReadService reportReadService,
    IActivitySummaryStore summaryStore)
{
    // Yazılan satır sayısını döndürür
    public async Task<int> SummarizeAsync(Company company, DateOnly date, CancellationToken cancellationToken = default)
    {
        HolidayDay? holiday = await reportReadService.GetHolidayAsync(company.Id, date, cancellationToken);
        ReportWorkDay companyDay = ReportWorkDayRules.ForCompany(company, date, holiday);

        // Hafta sonu ya da tam gün tatil: o güne ait (eski ayarla yazılmış olabilecek) satırlar da temizlenir
        if (!companyDay.IsWorkDay)
        {
            await summaryStore.ReplaceDayAsync(company.Id, date, [], cancellationToken);
            return 0;
        }

        DateTime nowUtc = DateTime.UtcNow;
        DateTime fromUtc = companyDay.StartUtc;
        DateTime toUtc = companyDay.EndUtc;

        IReadOnlyList<ActivityEventRow> events = await reportReadService.GetActivityEventsAsync(
            company.Id, null, fromUtc, toUtc, cancellationToken);

        if (events.Count == 0)
        {
            await summaryStore.ReplaceDayAsync(company.Id, date, [], cancellationToken);
            return 0;
        }

        IReadOnlyList<UserLeaveDay> leaves = await reportReadService.GetApprovedLeavesAsync(company.Id, null, date, cancellationToken);
        IReadOnlyList<PresenceInterval> meetings = await reportReadService.GetMeetingIntervalsAsync(company.Id, null, fromUtc, toUtc, nowUtc, cancellationToken);
        IReadOnlyList<PresenceInterval> calls = await reportReadService.GetCallIntervalsAsync(company.Id, null, fromUtc, toUtc, nowUtc, cancellationToken);

        ILookup<Guid, PresenceInterval> meetingsByUser = meetings.ToLookup(m => m.UserId);
        ILookup<Guid, PresenceInterval> callsByUser = calls.ToLookup(c => c.UserId);

        var summaries = new List<ActivityDailySummary>();

        foreach (IGrouping<Guid, ActivityEventRow> userEvents in events.GroupBy(e => e.UserId))
        {
            Guid userId = userEvents.Key;

            // Tam gün izinliyse gün sayılmaz (girse bile); yarım gün izinliyse sadece çalıştığı yarı
            UserLeaveDay? leave = ReportWorkDayRules.MergeLeaves(userId, leaves);
            ReportWorkDay userDay = ReportWorkDayRules.ForUser(companyDay, leave);
            if (!userDay.IsWorkDay)
            {
                continue;
            }

            ActivityTimeline timeline = ActivityTimelineBuilder.Build(
                userDay.StartUtc, userDay.EndUtc, userEvents, meetingsByUser[userId], callsByUser[userId], userDay.LunchUtc);

            // Mesai içinde hiç çevrimiçi olmadıysa satır yok (raporda 0)
            if (timeline.OnlineSeconds <= 0)
            {
                continue;
            }

            summaries.Add(new ActivityDailySummary
            {
                CompanyId = company.Id,
                UserId = userId,
                Date = date,
                PlannedWorkSeconds = userDay.PlannedSeconds,
                OnlineSeconds = timeline.OnlineSeconds,
                ActiveSeconds = timeline.ActiveSeconds,
                AwaySeconds = timeline.AwaySeconds,
                MeetingSeconds = timeline.MeetingSeconds,
                CallSeconds = timeline.CallSeconds,
                FirstOnlineAt = timeline.FirstOnlineAt,
                LastOnlineAt = timeline.LastOnlineAt,
                HourlyOnlineMinutes = HourlyActivity.OnlineMinutesByHour(timeline.Segments)
            });
        }

        await summaryStore.ReplaceDayAsync(company.Id, date, summaries, cancellationToken);
        return summaries.Count;
    }
}