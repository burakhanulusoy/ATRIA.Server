using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Reports.Results;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Reports.Services;

// Bir kişinin dönem raporu (Raporum; 4. adımda yöneticinin kişi raporu da bunu kullanır).
// Kurallar: proje notları, "Raporlar 3. adım kararları" ve "Raporum tasarım uyumu ve öğle arası".
// Günlerin hesabı ActivityPeriodLoader'da (şirket raporu da aynısını kullanır).
public class PersonalReportBuilder(
    ActivityPeriodLoader periodLoader,
    IReportReadService reportReadService,
    IWorkTaskReadService workTaskReadService)
{
    // requestedTo: istenen bitiş (bugünden sonra olabilir). Rakamlar bugüne kadar; görev cümlesi, izin günleri ve
    // önceki dönem istenen dönemin tamamına göre ("bu hafta" Pazar'a kadar biten görevleri de sayar).
    public async Task<PersonalReportResult> BuildAsync(
        Company company, Guid userId, DateOnly from, DateOnly requestedTo, CancellationToken cancellationToken = default)
    {
        DateOnly today = AppTimeZone.TodayInTurkey();
        DateOnly to = requestedTo > today ? today : requestedTo;
        Guid[] userIds = [userId];

        PersonPeriod current = (await periodLoader.LoadAsync(company, userIds, from, to, cancellationToken)).ForUser(userId);

        (DateOnly previousFrom, DateOnly previousTo) = GetPreviousPeriod(from, requestedTo);
        PersonPeriod previous = (await periodLoader.LoadAsync(company, userIds, previousFrom, previousTo, cancellationToken)).ForUser(userId);

        IReadOnlyDictionary<Guid, ReportLeaveDaysResult> leaveDays = await periodLoader.CountLeaveDaysAsync(company, userIds, from, requestedTo, cancellationToken);
        List<ReportDayResult> days = current.Days.Select(d => d.Result).ToList();
        List<ReportDayResult> previousDays = previous.Days.Select(d => d.Result).ToList();

        return new PersonalReportResult
        {
            UserId = userId,
            From = from,
            To = to,
            IncludesToday = to == today,
            WorkStartTime = company.WorkStartTime,
            WorkEndTime = company.WorkEndTime,
            LunchStartTime = company.LunchStartTime,
            LunchEndTime = company.LunchEndTime,
            Days = days,
            Totals = BuildTotals(days),
            Previous = new ReportPreviousPeriodResult
            {
                From = previousFrom,
                To = previousTo,
                HasData = previousDays.Any(d => ActivityPeriod.IsCounted(d.Kind)),
                OnlineSeconds = previousDays.Sum(d => d.OnlineSeconds),
                ActiveSeconds = previousDays.Sum(d => d.ActiveSeconds),
                AwaySeconds = previousDays.Sum(d => d.AwaySeconds)
            },
            MeetingCount = current.CountedMeetings.Count,
            Meetings = current.CountedMeetings
                .OrderByDescending(m => m.StartAt)
                .Select(m => new ReportMeetingResult
                {
                    MeetingId = m.SourceId,
                    Title = m.Label,
                    JoinedAt = m.StartAt,
                    Seconds = (int)Math.Round((m.EndAt - m.StartAt).TotalSeconds)
                })
                .ToList(),
            CallCount = current.CountedCallIds.Count,
            LeaveDays = leaveDays[userId],
            Tasks = await BuildTasksAsync(company, userId, from, requestedTo, today, cancellationToken)
        };
    }

    // Dönemin toplamları ve günlük ortalamaları. Şirket raporu da kullanır (bütün kişilerin günleri birlikte verilince
    // ortalama "kişi başına, günde" olur).
    public static ReportTotalsResult BuildTotals(IEnumerable<ReportDayResult> days)
    {
        List<ReportDayResult> counted = days.Where(d => ActivityPeriod.IsCounted(d.Kind)).ToList();

        var totals = new ReportTotalsResult
        {
            PlannedWorkSeconds = counted.Sum(d => (long)d.PlannedWorkSeconds),
            OnlineSeconds = counted.Sum(d => (long)d.OnlineSeconds),
            ActiveSeconds = counted.Sum(d => (long)d.ActiveSeconds),
            AwaySeconds = counted.Sum(d => (long)d.AwaySeconds),
            MeetingSeconds = counted.Sum(d => (long)d.MeetingSeconds),
            CallSeconds = counted.Sum(d => (long)d.CallSeconds),
            ExpectedWorkDays = counted.Sum(d => ActivityPeriod.WeightOf(d.Kind))
        };

        // Ortalama: tamamlanmış günler (bugün sürdüğü için girmez)
        List<ReportDayResult> completedDays = counted.Where(d => !d.IsToday).ToList();
        decimal completedWeight = completedDays.Sum(d => ActivityPeriod.WeightOf(d.Kind));
        if (completedWeight > 0)
        {
            totals.AverageOnlineSeconds = (int)Math.Round(completedDays.Sum(d => (long)d.OnlineSeconds) / completedWeight);
            totals.AverageActiveSeconds = (int)Math.Round(completedDays.Sum(d => (long)d.ActiveSeconds) / completedWeight);
            totals.AverageAwaySeconds = (int)Math.Round(completedDays.Sum(d => (long)d.AwaySeconds) / completedWeight);
        }

        return totals;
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
}