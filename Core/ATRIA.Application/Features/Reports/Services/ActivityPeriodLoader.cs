using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Reports.Helpers;
using ATRIA.Application.Features.Reports.Results;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Reports.Services;

// Bir dönemin aktiflik verisini BİR KEZ yükler, kişi kişi günlere ayırır. Raporum (tek kişi) ve şirket raporu
// (departman ya da bütün şirket) aynı hesabı kullanır; şirket raporunda kişi başına ayrı sorgu atılmaz.
//
// Günlerin rakamları:
// - Gece özetlenmiş günler (Company.ActivitySummarizedThrough'a kadar) özet tablosundan.
// - Henüz özetlenmemiş günler (bugün ve gece işi kaçtıysa öncesi) ham kayıtlardan, gece özetiyle AYNI hesapla.
// - Modül açılmadan, işe başlamadan önceki ve saklama süresinden eski günler "kayıt yok" (0 değil, ortalamaya girmez).
public class ActivityPeriodLoader(IReportReadService reportReadService)
{
    // to: bugünden sonra olmamalı (çağıran kırpar)
    public async Task<ActivityPeriod> LoadAsync(
        Company company, IReadOnlyCollection<Guid> userIds, DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        DateOnly today = AppTimeZone.TodayInTurkey();
        DateTime nowUtc = DateTime.UtcNow;
        DateTime periodStartUtc = AppTimeZone.TurkeyDayStartUtc(from);
        DateTime periodEndUtc = AppTimeZone.TurkeyDayStartUtc(to.AddDays(1));

        IReadOnlyDictionary<DateOnly, HolidayDay> holidays = await reportReadService.GetHolidaysBetweenAsync(company.Id, from, to, cancellationToken);
        IReadOnlyList<LeaveRangeRow> leaves = await reportReadService.GetApprovedLeavesBetweenAsync(company.Id, userIds, from, to, cancellationToken);
        IReadOnlyList<DailySummaryRow> summaries = await reportReadService.GetDailySummariesAsync(company.Id, userIds, from, to, cancellationToken);
        IReadOnlyList<PresenceInterval> meetings = await reportReadService.GetMeetingIntervalsAsync(company.Id, userIds, periodStartUtc, periodEndUtc, nowUtc, cancellationToken);
        IReadOnlyList<PresenceInterval> calls = await reportReadService.GetCallIntervalsAsync(company.Id, userIds, periodStartUtc, periodEndUtc, nowUtc, cancellationToken);
        IReadOnlyDictionary<Guid, DateOnly> employmentStarts = await reportReadService.GetEmploymentStartDatesAsync(company.Id, userIds, cancellationToken);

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

        // Raporun dayandığı en eski gün: modülün ilk kaydı ve saklama süresinden geç olanı (kişiye göre işe başlama da)
        DateOnly firstReportDate = await reportReadService.GetFirstReportDateAsync(company.Id, cancellationToken) ?? today;
        DateOnly retentionStart = today.AddMonths(-company.DailySummaryRetentionMonths);
        DateOnly companyDataStart = firstReportDate > retentionStart ? firstReportDate : retentionStart;

        // Şirketin günleri (kişiden bağımsız) bir kez hesaplanır
        var companyDays = new Dictionary<DateOnly, ReportWorkDay>();
        for (DateOnly date = from; date <= to; date = date.AddDays(1))
        {
            companyDays[date] = ReportWorkDayRules.ForCompany(company, date, holidays.GetValueOrDefault(date));
        }

        return new ActivityPeriod(
            from,
            to,
            today,
            nowUtc,
            liveFrom,
            companyDays,
            leaves.ToLookup(l => l.UserId),
            summaries.ToLookup(s => s.UserId),
            meetings.ToLookup(m => m.UserId),
            calls.ToLookup(c => c.UserId),
            liveEvents.ToLookup(e => e.UserId),
            userId => employmentStarts.TryGetValue(userId, out DateOnly hired) && hired > companyDataStart ? hired : companyDataStart);
    }

    // Dönemdeki onaylı izin günleri, kişi başına ve türüne göre: dönemin TAMAMI (ileri tarihli onaylı izinler de),
    // sadece şirketin iş günlerinde (hafta sonu ve tam gün tatil sayılmaz), yarım gün 0,5
    public async Task<IReadOnlyDictionary<Guid, ReportLeaveDaysResult>> CountLeaveDaysAsync(
        Company company, IReadOnlyCollection<Guid> userIds, DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        IReadOnlyDictionary<DateOnly, HolidayDay> holidays = await reportReadService.GetHolidaysBetweenAsync(company.Id, from, to, cancellationToken);
        IReadOnlyList<LeaveRangeRow> leaveRows = await reportReadService.GetApprovedLeavesBetweenAsync(company.Id, userIds, from, to, cancellationToken);

        var result = userIds.Distinct().ToDictionary(id => id, _ => new ReportLeaveDaysResult());
        foreach (LeaveRangeRow leave in leaveRows)
        {
            ReportLeaveDaysResult days = result[leave.UserId];
            DateOnly start = leave.StartDate > from ? leave.StartDate : from;
            DateOnly end = leave.EndDate < to ? leave.EndDate : to;

            for (DateOnly date = start; date <= end; date = date.AddDays(1))
            {
                if (!ReportWorkDayRules.ForCompany(company, date, holidays.GetValueOrDefault(date)).IsWorkDay)
                {
                    continue;
                }

                decimal amount = leave.HalfDay is null ? 1m : 0.5m;
                switch (leave.Type)
                {
                    case LeaveType.Annual: days.Annual += amount; break;
                    case LeaveType.Excuse: days.Excuse += amount; break;
                    case LeaveType.Sick: days.Sick += amount; break;
                }
            }
        }

        foreach (ReportLeaveDaysResult days in result.Values)
        {
            days.Total = (days.Annual ?? 0m) + (days.Excuse ?? 0m) + (days.Sick ?? 0m);
        }

        return result;
    }
}

// Yüklenmiş dönem. ForUser kişinin günlerini hesaplar (veritabanına gitmez).
public class ActivityPeriod(
    DateOnly from,
    DateOnly to,
    DateOnly today,
    DateTime nowUtc,
    DateOnly liveFrom,
    IReadOnlyDictionary<DateOnly, ReportWorkDay> companyDays,
    ILookup<Guid, LeaveRangeRow> leaves,
    ILookup<Guid, DailySummaryRow> summaries,
    ILookup<Guid, PresenceInterval> meetings,
    ILookup<Guid, PresenceInterval> calls,
    ILookup<Guid, ActivityEventRow> liveEvents,
    Func<Guid, DateOnly> dataStartOf)
{
    public DateOnly From => from;
    public DateOnly To => to;

    public PersonPeriod ForUser(Guid userId)
    {
        DateOnly dataStart = dataStartOf(userId);
        Dictionary<DateOnly, DailySummaryRow> userSummaries = summaries[userId].ToDictionary(s => s.Date);
        List<LeaveRangeRow> userLeaves = leaves[userId].ToList();
        List<PresenceInterval> userMeetings = meetings[userId].ToList();
        List<PresenceInterval> userCalls = calls[userId].ToList();
        List<ActivityEventRow> userEvents = liveEvents[userId].ToList();

        var person = new PersonPeriod(userId);
        var countedMeetings = new Dictionary<Guid, PresenceInterval>();

        for (DateOnly date = from; date <= to; date = date.AddDays(1))
        {
            ReportWorkDay companyDay = companyDays[date];
            List<UserLeaveDay> dayLeaves = userLeaves
                .Where(l => l.StartDate <= date && l.EndDate >= date)
                .Select(l => new UserLeaveDay(l.UserId, l.HalfDay, l.Type))
                .ToList();
            ReportWorkDay userDay = ReportWorkDayRules.ForUser(companyDay, ReportWorkDayRules.MergeLeaves(userId, dayLeaves));

            ReportDayKind kind = KindOf(userDay, date < dataStart);
            var result = new ReportDayResult
            {
                Date = date,
                Kind = kind,
                IsToday = date == today,
                HolidayName = userDay.HolidayName,
                LeaveType = userDay.LeaveType,
                PlannedWorkSeconds = IsCounted(kind) ? userDay.PlannedSeconds : 0
            };
            var day = new PersonDay(userDay, result);
            person.Days.Add(day);

            if (!IsCounted(kind))
            {
                continue;
            }

            if (date >= liveFrom)
            {
                DateTime endUtc = userDay.EndUtc < nowUtc ? userDay.EndUtc : nowUtc;
                ActivityTimeline timeline = ActivityTimelineBuilder.Build(userDay.StartUtc, endUtc, userEvents, userMeetings, userCalls, userDay.LunchUtc);
                Fill(result, timeline);
                day.HourlyOnlineMinutes = HourlyActivity.OnlineMinutesByHour(timeline.Segments);
            }
            else if (userSummaries.TryGetValue(date, out DailySummaryRow? summary))
            {
                Fill(result, summary);
                day.HourlyOnlineMinutes = summary.HourlyOnlineMinutes.Length == 24 ? summary.HourlyOnlineMinutes : new int[24];
            }

            // Toplantı ve görüşme sayısı: mesai içinde (öğle arası hariç) süren ve katıldığı
            foreach (PresenceInterval meeting in userMeetings.Where(m => OverlapsWork(userDay, m)))
            {
                countedMeetings.TryAdd(meeting.SourceId, meeting);
            }
            foreach (PresenceInterval call in userCalls.Where(c => OverlapsWork(userDay, c)))
            {
                person.CountedCallIds.Add(call.SourceId);
            }
        }

        person.CountedMeetings.AddRange(countedMeetings.Values);
        return person;
    }

    // Rakamı olan gün: çalışılması gereken ve kaydı olan gün
    public static bool IsCounted(ReportDayKind kind)
    {
        return kind is ReportDayKind.WorkDay or ReportDayKind.HalfDayHoliday or ReportDayKind.HalfDayLeave;
    }

    // Günlük ortalamada kaç gün: tam iş günü 1, arife ya da yarım gün izin 0,5
    public static decimal WeightOf(ReportDayKind kind)
    {
        return !IsCounted(kind) ? 0m
            : kind is ReportDayKind.HalfDayHoliday or ReportDayKind.HalfDayLeave ? 0.5m
            : 1m;
    }

    private static ReportDayKind KindOf(ReportWorkDay day, bool beforeDataStart)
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
}

// Bir kişinin dönemi: günleri, sayılan toplantıları (mesai içinde katıldığı) ve görüşmeleri
public class PersonPeriod(Guid userId)
{
    public Guid UserId => userId;
    public List<PersonDay> Days { get; } = [];
    public List<PresenceInterval> CountedMeetings { get; } = [];
    public HashSet<Guid> CountedCallIds { get; } = [];

    public IEnumerable<PersonDay> CountedDays => Days.Where(d => ActivityPeriod.IsCounted(d.Result.Kind));
}

// Bir kişinin bir günü: gün kuralları (mesai aralığı, öğle arası), rapordaki rakamlar ve saat saat çevrimiçi dakikalar
public class PersonDay(ReportWorkDay workDay, ReportDayResult result)
{
    public ReportWorkDay WorkDay => workDay;
    public ReportDayResult Result => result;
    public int[] HourlyOnlineMinutes { get; set; } = new int[24];
}