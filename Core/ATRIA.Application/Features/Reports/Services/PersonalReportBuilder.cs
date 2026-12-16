using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Reports.Helpers;
using ATRIA.Application.Features.Reports.Results;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Reports.Services;

// Bir kişinin dönem raporu (Raporum; 4. adımda yöneticinin kişi raporu da bunu kullanır).
// Kurallar: proje notları, "Raporlar 3. adım kararları" ve "Raporum tasarım uyumu ve öğle arası".
//
// Günlerin rakamları:
// - Gece özetlenmiş günler (Company.ActivitySummarizedThrough'a kadar) özet tablosundan.
// - Henüz özetlenmemiş günler (bugün ve gece işi kaçtıysa öncesi) ham kayıtlardan, gece özetiyle AYNI hesapla.
// - Modül açılmadan, işe başlamadan önceki ve saklama süresinden eski günler "kayıt yok" (0 değil, ortalamaya girmez).
public class PersonalReportBuilder(
    IReportReadService reportReadService,
    IWorkTaskReadService workTaskReadService)
{
    // requestedTo: istenen bitiş (bugünden sonra olabilir). Rakamlar bugüne kadar; görev cümlesi ve önceki dönem
    // istenen dönemin tamamına göre ("bu hafta" Pazar'a kadar biten görevleri de sayar).
    public async Task<PersonalReportResult> BuildAsync(
        Company company, Guid userId, DateOnly from, DateOnly requestedTo, CancellationToken cancellationToken = default)
    {
        DateOnly today = AppTimeZone.TodayInTurkey();
        DateTime nowUtc = DateTime.UtcNow;
        DateOnly to = requestedTo > today ? today : requestedTo;

        DateOnly dataStart = await GetDataStartAsync(company, userId, today, cancellationToken);

        PeriodData current = await LoadPeriodAsync(company, userId, from, to, today, nowUtc, dataStart, cancellationToken);

        (DateOnly previousFrom, DateOnly previousTo) = GetPreviousPeriod(from, requestedTo);
        PeriodData previous = await LoadPeriodAsync(company, userId, previousFrom, previousTo, today, nowUtc, dataStart, cancellationToken);

        var result = new PersonalReportResult
        {
            UserId = userId,
            From = from,
            To = to,
            IncludesToday = to == today,
            WorkStartTime = company.WorkStartTime,
            WorkEndTime = company.WorkEndTime,
            LunchStartTime = company.LunchStartTime,
            LunchEndTime = company.LunchEndTime,
            Days = current.Days,
            Totals = BuildTotals(current.Days),
            Previous = new ReportPreviousPeriodResult
            {
                From = previousFrom,
                To = previousTo,
                HasData = previous.Days.Any(d => IsCountedDay(d.Kind)),
                OnlineSeconds = previous.Days.Sum(d => d.OnlineSeconds),
                ActiveSeconds = previous.Days.Sum(d => d.ActiveSeconds),
                AwaySeconds = previous.Days.Sum(d => d.AwaySeconds)
            },
            MeetingCount = current.Meetings.Count,
            Meetings = current.Meetings
                .OrderByDescending(m => m.StartAt)
                .Select(m => new ReportMeetingResult
                {
                    MeetingId = m.SourceId,
                    Title = m.Label,
                    JoinedAt = m.StartAt,
                    Seconds = (int)Math.Round((m.EndAt - m.StartAt).TotalSeconds)
                })
                .ToList(),
            CallCount = current.CallCount,
            LeaveDays = await CountLeaveDaysAsync(company, userId, from, requestedTo, cancellationToken),
            Tasks = await BuildTasksAsync(company, userId, from, requestedTo, today, cancellationToken)
        };

        return result;
    }

    // Raporun dayandığı en eski gün: modülün ilk kaydı, saklama süresi ve işe başlama tarihinden en geç olanı
    private async Task<DateOnly> GetDataStartAsync(Company company, Guid userId, DateOnly today, CancellationToken cancellationToken)
    {
        DateOnly firstReportDate = await reportReadService.GetFirstReportDateAsync(company.Id, cancellationToken) ?? today;
        DateOnly retentionStart = today.AddMonths(-company.DailySummaryRetentionMonths);
        DateOnly? employmentStart = await reportReadService.GetEmploymentStartDateAsync(company.Id, userId, cancellationToken);

        DateOnly dataStart = firstReportDate > retentionStart ? firstReportDate : retentionStart;
        if (employmentStart is DateOnly hired && hired > dataStart)
        {
            dataStart = hired;
        }

        return dataStart;
    }

    // Tam takvim ayı istendiyse bir önceki takvim ayı; değilse aynı uzunlukta hemen önceki dönem (haftalık: geçen hafta)
    private static (DateOnly From, DateOnly To) GetPreviousPeriod(DateOnly from, DateOnly requestedTo)
    {
        bool isCalendarMonth = from.Day == 1
                               && requestedTo.Year == from.Year
                               && requestedTo.Month == from.Month
                               && requestedTo.Day == DateTime.DaysInMonth(from.Year, from.Month);
        if (isCalendarMonth)
        {
            DateOnly previousFrom = from.AddMonths(-1);
            return (previousFrom, from.AddDays(-1));
        }

        int length = requestedTo.DayNumber - from.DayNumber + 1;
        return (from.AddDays(-length), from.AddDays(-1));
    }

    private async Task<PeriodData> LoadPeriodAsync(
        Company company, Guid userId, DateOnly from, DateOnly to, DateOnly today, DateTime nowUtc, DateOnly dataStart,
        CancellationToken cancellationToken)
    {
        Guid[] userIds = [userId];
        DateTime periodStartUtc = AppTimeZone.TurkeyDayStartUtc(from);
        DateTime periodEndUtc = AppTimeZone.TurkeyDayStartUtc(to.AddDays(1));

        IReadOnlyDictionary<DateOnly, HolidayDay> holidays = await reportReadService.GetHolidaysBetweenAsync(company.Id, from, to, cancellationToken);
        IReadOnlyList<LeaveRangeRow> leaveRows = await reportReadService.GetApprovedLeavesBetweenAsync(company.Id, userIds, from, to, cancellationToken);
        Dictionary<DateOnly, DailySummaryRow> summaries = (await reportReadService.GetDailySummariesAsync(company.Id, userIds, from, to, cancellationToken))
            .ToDictionary(s => s.Date);
        IReadOnlyList<PresenceInterval> meetings = await reportReadService.GetMeetingIntervalsAsync(company.Id, userIds, periodStartUtc, periodEndUtc, nowUtc, cancellationToken);
        IReadOnlyList<PresenceInterval> calls = await reportReadService.GetCallIntervalsAsync(company.Id, userIds, periodStartUtc, periodEndUtc, nowUtc, cancellationToken);

        // Henüz özetlenmemiş günler ham kayıtlardan hesaplanır (bugün ve gece işi kaçtıysa öncesi)
        DateOnly liveFrom = company.ActivitySummarizedThrough is DateOnly summarizedThrough && summarizedThrough >= from
            ? summarizedThrough.AddDays(1)
            : from;
        IReadOnlyList<ActivityEventRow> liveEvents = [];
        if (liveFrom <= to)
        {
            DateTime liveEndUtc = periodEndUtc < nowUtc ? periodEndUtc : nowUtc;
            liveEvents = await reportReadService.GetActivityEventsAsync(
                company.Id, userIds, AppTimeZone.TurkeyDayStartUtc(liveFrom), liveEndUtc, cancellationToken);
        }

        var data = new PeriodData();
        var countedMeetings = new Dictionary<Guid, PresenceInterval>();
        var countedCalls = new HashSet<Guid>();

        for (DateOnly date = from; date <= to; date = date.AddDays(1))
        {
            ReportWorkDay companyDay = ReportWorkDayRules.ForCompany(company, date, holidays.GetValueOrDefault(date));
            List<UserLeaveDay> dayLeaves = leaveRows
                .Where(l => l.StartDate <= date && l.EndDate >= date)
                .Select(l => new UserLeaveDay(l.UserId, l.HalfDay, l.Type))
                .ToList();
            ReportWorkDay userDay = ReportWorkDayRules.ForUser(companyDay, ReportWorkDayRules.MergeLeaves(userId, dayLeaves));


            ReportDayKind kind = GetKind(userDay, date < dataStart);
            var day = new ReportDayResult
            {
                Date = date,
                Kind = kind,
                IsToday = date == today,
                HolidayName = userDay.HolidayName,
                LeaveType = userDay.LeaveType,
                PlannedWorkSeconds = IsCountedDay(kind) ? userDay.PlannedSeconds : 0
            };
            data.Days.Add(day);

            if (!IsCountedDay(kind))
            {
                continue;
            }

            if (date >= liveFrom)
            {
                DateTime endUtc = userDay.EndUtc < nowUtc ? userDay.EndUtc : nowUtc;
                ActivityTimeline timeline = ActivityTimelineBuilder.Build(userDay.StartUtc, endUtc, liveEvents, meetings, calls, userDay.LunchUtc);
                Fill(day, timeline);
            }
            else if (summaries.TryGetValue(date, out DailySummaryRow? summary))
            {
                Fill(day, summary);
            }

            // Toplantı ve görüşme sayısı: mesai içinde (öğle arası hariç) süren ve katıldığı
            foreach (PresenceInterval meeting in meetings.Where(m => OverlapsWork(userDay, m)))
            {
                countedMeetings.TryAdd(meeting.SourceId, meeting);
            }
            foreach (PresenceInterval call in calls.Where(c => OverlapsWork(userDay, c)))
            {
                countedCalls.Add(call.SourceId);
            }
        }

        data.Meetings = countedMeetings.Values.ToList();
        data.CallCount = countedCalls.Count;
        return data;
    }


    // Dönemdeki onaylı izin günleri, türüne göre: istenen dönemin TAMAMI (ileri tarihli onaylı izinler de),
    // sadece şirketin iş günlerinde (hafta sonu ve tam gün tatil sayılmaz), yarım gün 0,5
    private async Task<ReportLeaveDaysResult> CountLeaveDaysAsync(
        Company company, Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        IReadOnlyDictionary<DateOnly, HolidayDay> holidays = await reportReadService.GetHolidaysBetweenAsync(company.Id, from, to, cancellationToken);
        IReadOnlyList<LeaveRangeRow> leaveRows = await reportReadService.GetApprovedLeavesBetweenAsync(company.Id, [userId], from, to, cancellationToken);

        var leaveDays = new ReportLeaveDaysResult();
        foreach (LeaveRangeRow leave in leaveRows)
        {
            DateOnly start = leave.StartDate > from ? leave.StartDate : from;
            DateOnly end = leave.EndDate < to ? leave.EndDate : to;

            for (DateOnly date = start; date <= end; date = date.AddDays(1))
            {
                if (ReportWorkDayRules.ForCompany(company, date, holidays.GetValueOrDefault(date)).IsWorkDay)
                {
                    AddLeaveDay(leaveDays, leave.Type, leave.HalfDay is null ? 1m : 0.5m);
                }
            }
        }

        leaveDays.Total = leaveDays.Annual + leaveDays.Excuse + leaveDays.Sick;
        return leaveDays;
    }

    private async Task<ReportTasksResult> BuildTasksAsync(
        Company company, Guid userId, DateOnly from, DateOnly requestedTo, DateOnly today, CancellationToken cancellationToken)
    {
        DateTime fromUtc = AppTimeZone.TurkeyDayStartUtc(from);
        DateTime toUtc = AppTimeZone.TurkeyDayStartUtc(requestedTo.AddDays(1));

        IReadOnlyList<ReportTaskRow> rows = await reportReadService.GetTasksForReportAsync(
            company.Id, userId, from, requestedTo, fromUtc, toUtc, cancellationToken);

        List<ReportTaskRow> due = rows.Where(t => t.DueDate >= from && t.DueDate <= requestedTo).ToList();
        List<ReportTaskRow> completed = rows
            .Where(t => t.Status == WorkTaskStatus.Done && t.CompletedAt >= fromUtc && t.CompletedAt < toUtc)
            .ToList();
        int completedOnTime = completed.Count(t => DateOnly.FromDateTime(AppTimeZone.ToTurkeyTime(t.CompletedAt!.Value)) <= t.DueDate);

        WorkTaskCounts counts = await workTaskReadService.GetUserTaskCountsAsync(userId, today, cancellationToken);

        return new ReportTasksResult
        {
            DueTotal = due.Count,
            DueCompleted = due.Count(t => t.Status == WorkTaskStatus.Done),
            DueRemaining = due
                .Where(t => t.Status != WorkTaskStatus.Done)
                .Select(t => new ReportTaskItemResult
                {
                    Id = t.Id,
                    Title = t.Title,
                    DueDate = t.DueDate,
                    Status = t.Status,
                    IsOverdue = t.Status == WorkTaskStatus.ToDo && t.DueDate < today
                })
                .ToList(),
            CompletedInPeriod = completed.Count,
            CompletedOnTime = completedOnTime,
            CompletedLate = completed.Count - completedOnTime,
            OpenNow = counts.ToDo + counts.AwaitingApproval + counts.Overdue,
            OverdueNow = counts.Overdue
        };
    }

    private static ReportTotalsResult BuildTotals(List<ReportDayResult> days)
    {
        List<ReportDayResult> counted = days.Where(d => IsCountedDay(d.Kind)).ToList();

        var totals = new ReportTotalsResult
        {
            PlannedWorkSeconds = counted.Sum(d => d.PlannedWorkSeconds),
            OnlineSeconds = counted.Sum(d => d.OnlineSeconds),
            ActiveSeconds = counted.Sum(d => d.ActiveSeconds),
            AwaySeconds = counted.Sum(d => d.AwaySeconds),
            MeetingSeconds = counted.Sum(d => d.MeetingSeconds),
            CallSeconds = counted.Sum(d => d.CallSeconds),
            ExpectedWorkDays = counted.Sum(d => WeightOf(d))
        };

        // Ortalama: tamamlanmış günler (bugün sürdüğü için girmez)
        List<ReportDayResult> completedDays = counted.Where(d => !d.IsToday).ToList();
        decimal completedWeight = completedDays.Sum(d => WeightOf(d));
        if (completedWeight > 0)
        {
            totals.AverageOnlineSeconds = (int)Math.Round(completedDays.Sum(d => d.OnlineSeconds) / completedWeight);
            totals.AverageActiveSeconds = (int)Math.Round(completedDays.Sum(d => d.ActiveSeconds) / completedWeight);
            totals.AverageAwaySeconds = (int)Math.Round(completedDays.Sum(d => d.AwaySeconds) / completedWeight);
        }

        return totals;
    }

    // Günlük ortalamada kaç gün: tam iş günü 1, arife ya da yarım gün izin 0,5
    private static decimal WeightOf(ReportDayResult day)
    {
        return day.Kind is ReportDayKind.HalfDayHoliday or ReportDayKind.HalfDayLeave ? 0.5m : 1m;
    }

    // Rakamı olan gün: çalışılması gereken ve kaydı olan gün
    private static bool IsCountedDay(ReportDayKind kind)
    {
        return kind is ReportDayKind.WorkDay or ReportDayKind.HalfDayHoliday or ReportDayKind.HalfDayLeave;
    }

    private static ReportDayKind GetKind(ReportWorkDay day, bool beforeDataStart)
    {
        if (!day.IsWorkDay)
        {
            return day.OffReason switch
            {
                ReportDayOffReason.Holiday => ReportDayKind.Holiday,
                ReportDayOffReason.OnLeave => ReportDayKind.OnLeave,
                _ => ReportDayKind.NotWorkDay
            };
        }

        if (beforeDataStart)
        {
            return ReportDayKind.NoData;
        }

        if (day.HalfDayLeave is not null)
        {
            return ReportDayKind.HalfDayLeave;
        }

        return day.IsHalfDayHoliday ? ReportDayKind.HalfDayHoliday : ReportDayKind.WorkDay;
    }

    // Toplantı ya da görüşme kişinin o günkü mesaisiyle (öğle arası hariç) kesişiyor mu?
    private static bool OverlapsWork(ReportWorkDay day, PresenceInterval interval)
    {
        if (!Overlaps(interval.StartAt, interval.EndAt, day.StartUtc, day.EndUtc))
        {
            return false;
        }

        UtcRange? lunch = day.LunchUtc;
        if (lunch is null)
        {
            return true;
        }

        // Sadece öğle arasının içinde kaldıysa sayılmaz
        return Overlaps(interval.StartAt, interval.EndAt, day.StartUtc, lunch.Start)
               || Overlaps(interval.StartAt, interval.EndAt, lunch.End, day.EndUtc);
    }

    private static bool Overlaps(DateTime start, DateTime end, DateTime otherStart, DateTime otherEnd)
    {
        return start < otherEnd && end > otherStart && otherEnd > otherStart;
    }

    private static void AddLeaveDay(ReportLeaveDaysResult leaveDays, LeaveType type, decimal days)
    {
        switch (type)
        {
            case LeaveType.Annual: leaveDays.Annual += days; break;
            case LeaveType.Excuse: leaveDays.Excuse += days; break;
            case LeaveType.Sick: leaveDays.Sick += days; break;
        }
    }

    private static void Fill(ReportDayResult day, ActivityTimeline timeline)
    {
        day.OnlineSeconds = timeline.OnlineSeconds;
        day.ActiveSeconds = timeline.ActiveSeconds;
        day.AwaySeconds = timeline.AwaySeconds;
        day.MeetingSeconds = timeline.MeetingSeconds;
        day.CallSeconds = timeline.CallSeconds;
        day.FirstOnlineAt = timeline.FirstOnlineAt;
        day.LastOnlineAt = timeline.LastOnlineAt;
    }

    private static void Fill(ReportDayResult day, DailySummaryRow summary)
    {
        day.OnlineSeconds = summary.OnlineSeconds;
        day.ActiveSeconds = summary.ActiveSeconds;
        day.AwaySeconds = summary.AwaySeconds;
        day.MeetingSeconds = summary.MeetingSeconds;
        day.CallSeconds = summary.CallSeconds;
        day.FirstOnlineAt = summary.FirstOnlineAt;
        day.LastOnlineAt = summary.LastOnlineAt;
    }

    private sealed class PeriodData
    {
        public List<ReportDayResult> Days { get; } = [];
        public List<PresenceInterval> Meetings { get; set; } = [];
        public int CallCount { get; set; }
    }
}