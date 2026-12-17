using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Enums;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ATRIA.Persistence.Services;

// Şirket filtresi kapatılır, şirket ELLE verilir (soft delete filtresi çalışmaya devam eder).
public class ReportReadService(AppDbContext context) : IReportReadService
{
    public async Task<IReadOnlyList<ActivityEventRow>> GetActivityEventsAsync(
        Guid companyId, IReadOnlyCollection<Guid>? userIds, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default)
    {
        var events = context.ActivityEvents
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(e => e.CompanyId == companyId);

        if (userIds is not null)
        {
            events = events.Where(e => userIds.Contains(e.UserId));
        }

        // Aralık başlamadan önceki son kayıt: kendisinden sonra (aralık başına kadar) aynı kişiye ait kayıt yok.
        // Aynı anda iki kaydı olabilir (bağlandı ve hiç hareket etmeden uzaklaştı: uzakta kaydı bağlanma anına yazılır);
        // sondan başa sıralanır, kişi başına ilki (en son yazılan) alınır.
        List<ActivityEventRow> before = await events
            .Where(e => e.OccurredAt < fromUtc)
            .Where(e => !events.Any(later => later.UserId == e.UserId && later.OccurredAt > e.OccurredAt && later.OccurredAt < fromUtc))
            .OrderByDescending(e => e.OccurredAt)
            .ThenByDescending(e => e.Id)
            .Select(e => new ActivityEventRow(e.UserId, e.State, e.OccurredAt))
            .ToListAsync(cancellationToken);

        List<ActivityEventRow> inRange = await events
            .Where(e => e.OccurredAt >= fromUtc && e.OccurredAt < toUtc)
            .OrderBy(e => e.OccurredAt)
            .ThenBy(e => e.Id)
            .Select(e => new ActivityEventRow(e.UserId, e.State, e.OccurredAt))
            .ToListAsync(cancellationToken);

        return before.DistinctBy(e => e.UserId).Concat(inRange).ToList();
    }

    public async Task<IReadOnlyList<PresenceInterval>> GetMeetingIntervalsAsync(
        Guid companyId, IReadOnlyCollection<Guid>? userIds, DateTime fromUtc, DateTime toUtc, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        var participants = context.MeetingParticipants
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(p => p.CompanyId == companyId
                        && p.FirstJoinedAt != null
                        && p.FirstJoinedAt < toUtc
                        && (p.Meeting.EndedAt == null || p.Meeting.EndedAt > fromUtc));

        if (userIds is not null)
        {
            participants = participants.Where(p => userIds.Contains(p.UserId));
        }

        var rows = await participants
            .Select(p => new
            {
                p.UserId,
                p.MeetingId,
                p.Meeting.Title,
                StartAt = p.FirstJoinedAt!.Value,
                p.IsConnected,
                p.LastLeftAt,
                MeetingEndedAt = p.Meeting.EndedAt
            })
            .ToListAsync(cancellationToken);

        // İlk katılıştan son ayrılışa (15 Aralık 2026 kararı: aradaki çıkışlar ayrıca tutulmaz).
        // Hâlâ bağlıysa toplantının bitişine ya da şimdiye kadar.
        return rows
            .Select(r =>
            {
                DateTime endAt = r.IsConnected
                    ? r.MeetingEndedAt ?? nowUtc
                    : r.LastLeftAt ?? r.MeetingEndedAt ?? nowUtc;
                return new PresenceInterval(r.UserId, r.StartAt, endAt, r.MeetingId, r.Title);
            })
            .Where(i => i.EndAt > fromUtc && i.EndAt > i.StartAt)
            .ToList();
    }

    public async Task<IReadOnlyList<PresenceInterval>> GetCallIntervalsAsync(
        Guid companyId, IReadOnlyCollection<Guid>? userIds, DateTime fromUtc, DateTime toUtc, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        var rows = await context.Calls
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(c => c.CompanyId == companyId
                        && c.AnsweredAt != null
                        && c.AnsweredAt < toUtc
                        && (c.EndedAt == null || c.EndedAt > fromUtc))
            .Select(c => new
            {
                c.Id,
                c.CallerId,
                c.CalleeId,
                CallerName = c.Caller.FirstName + " " + c.Caller.LastName,
                CalleeName = c.Callee.FirstName + " " + c.Callee.LastName,
                StartAt = c.AnsweredAt!.Value,
                c.EndedAt
            })
            .ToListAsync(cancellationToken);

        // Her görüşmenin iki tarafı ayrı satır; etiket karşı tarafın adı (Angular "Elif Şahin ile görüşme" yazar)
        return rows
            .SelectMany(r => new[]
            {
                new PresenceInterval(r.CallerId, r.StartAt, r.EndedAt ?? nowUtc, r.Id, r.CalleeName),
                new PresenceInterval(r.CalleeId, r.StartAt, r.EndedAt ?? nowUtc, r.Id, r.CallerName)
            })
            .Where(i => userIds is null || userIds.Contains(i.UserId))
            .ToList();
    }

    public async Task<IReadOnlyList<UserLeaveDay>> GetApprovedLeavesAsync(
        Guid companyId, IReadOnlyCollection<Guid>? userIds, DateOnly date, CancellationToken cancellationToken = default)
    {
        var leaves = context.LeaveRequests
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(l => l.CompanyId == companyId
                        && l.Status == LeaveStatus.Approved
                        && l.StartDate <= date
                        && l.EndDate >= date);

        if (userIds is not null)
        {
            leaves = leaves.Where(l => userIds.Contains(l.UserId));
        }

        return await leaves
            .Select(l => new UserLeaveDay(l.UserId, l.HalfDay, l.Type))
            .ToListAsync(cancellationToken);
    }

    public async Task<HolidayDay?> GetHolidayAsync(Guid companyId, DateOnly date, CancellationToken cancellationToken = default)
    {
        return await context.CompanyHolidays
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(h => h.CompanyId == companyId && h.Date == date)
            .Select(h => new HolidayDay(h.Name, h.IsHalfDay))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<DateTime?> GetFirstActivityAtAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        return await context.ActivityEvents
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(e => e.CompanyId == companyId)
            .MinAsync(e => (DateTime?)e.OccurredAt, cancellationToken);
    }

    public async Task<IReadOnlyList<DailySummaryRow>> GetDailySummariesAsync(
        Guid companyId, IReadOnlyCollection<Guid>? userIds, DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        var summaries = context.ActivityDailySummaries
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(s => s.CompanyId == companyId && s.Date >= from && s.Date <= to);

        if (userIds is not null)
        {
            summaries = summaries.Where(s => userIds.Contains(s.UserId));
        }

        return await summaries
            .Select(s => new DailySummaryRow(
                s.UserId, s.Date, s.PlannedWorkSeconds, s.OnlineSeconds, s.ActiveSeconds, s.AwaySeconds,
                               s.MeetingSeconds, s.CallSeconds, s.FirstOnlineAt, s.LastOnlineAt, s.HourlyOnlineMinutes))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<LeaveRangeRow>> GetApprovedLeavesBetweenAsync(
        Guid companyId, IReadOnlyCollection<Guid>? userIds, DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        var leaves = context.LeaveRequests
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(l => l.CompanyId == companyId
                        && l.Status == LeaveStatus.Approved
                        && l.StartDate <= to
                        && l.EndDate >= from);

        if (userIds is not null)
        {
            leaves = leaves.Where(l => userIds.Contains(l.UserId));
        }

        return await leaves
            .Select(l => new LeaveRangeRow(l.UserId, l.StartDate, l.EndDate, l.HalfDay, l.Type))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<DateOnly, HolidayDay>> GetHolidaysBetweenAsync(
        Guid companyId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        var holidays = await context.CompanyHolidays
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(h => h.CompanyId == companyId && h.Date >= from && h.Date <= to)
            .Select(h => new { h.Date, h.Name, h.IsHalfDay })
            .ToListAsync(cancellationToken);

        // Aynı güne iki tatil girilmişse ilki
        return holidays
            .GroupBy(h => h.Date)
            .ToDictionary(g => g.Key, g => new HolidayDay(g.First().Name, g.First().IsHalfDay));
    }

    public async Task<DateOnly?> GetFirstReportDateAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        DateTime? firstEventAt = await GetFirstActivityAtAsync(companyId, cancellationToken);

        DateOnly? firstSummaryDate = await context.ActivityDailySummaries
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(s => s.CompanyId == companyId)
            .MinAsync(s => (DateOnly?)s.Date, cancellationToken);

        DateOnly? firstEventDate = firstEventAt is DateTime at
            ? DateOnly.FromDateTime(AppTimeZone.ToTurkeyTime(at))
            : null;

        if (firstEventDate is null)
        {
            return firstSummaryDate;
        }

        if (firstSummaryDate is null)
        {
            return firstEventDate;
        }

        return firstEventDate < firstSummaryDate ? firstEventDate : firstSummaryDate;
    }

    public async Task<ReportPersonRow?> GetReportPersonAsync(Guid companyId, Guid userId, CancellationToken cancellationToken = default)
    {
        return await context.Users
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(u => u.Id == userId && u.CompanyId == companyId)
            .Select(u => new ReportPersonRow(
                u.FirstName,
                u.LastName,
                u.Title,
                u.DepartmentId,
                u.Department != null ? u.Department.Name : null,
                u.Status))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ReportPersonOptionRow>> SearchReportPeopleAsync(
        Guid companyId, IReadOnlyCollection<Guid>? departmentIds, bool includeClosed, string? search, int limit,
        CancellationToken cancellationToken = default)
    {
        var users = context.Users
            .Where(u => u.CompanyId == companyId
                        && (u.Status == AccountStatus.Active
                            || u.Status == AccountStatus.PendingFirstLogin
                            || (includeClosed && u.Status == AccountStatus.Closed)));

        if (departmentIds is not null)
        {
            users = users.Where(u => u.DepartmentId != null && departmentIds.Contains(u.DepartmentId.Value));
        }

        // ILIKE: büyük/küçük harf duyarsız; "%" ve "_" joker gibi çalışmasın diye kaçış (Kişiler aramasıyla aynı)
        if (!string.IsNullOrWhiteSpace(search))
        {
            string escaped = search.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
            string pattern = $"%{escaped}%";

            users = users.Where(u =>
                EF.Functions.ILike(u.FirstName + " " + u.LastName, pattern, "\\") ||
                EF.Functions.ILike(u.Title, pattern, "\\"));
        }

        return await users
            .OrderBy(u => u.FirstName)
            .ThenBy(u => u.LastName)
            .Take(limit)
            .Select(u => new ReportPersonOptionRow(
                u.Id,
                u.FirstName,
                u.LastName,
                u.Title,
                u.Department != null ? u.Department.Name : null,
                u.Status))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, DateOnly>> GetEmploymentStartDatesAsync(
     Guid companyId, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default)
    {
        var rows = await context.EmployeeProfiles
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(p => p.CompanyId == companyId && userIds.Contains(p.UserId) && p.StartDate != null)
            .Select(p => new { p.UserId, StartDate = p.StartDate!.Value })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(r => r.UserId)
            .ToDictionary(g => g.Key, g => g.First().StartDate);
    }

    public async Task<IReadOnlyList<ReportScopePerson>> GetReportPeopleAsync(
     Guid companyId, IReadOnlyCollection<Guid>? departmentIds, bool includeClosed = false, CancellationToken cancellationToken = default)
    {
        var users = context.Users
            .Where(u => u.CompanyId == companyId
                        && (u.Status == AccountStatus.Active
                            || u.Status == AccountStatus.PendingFirstLogin
                            || (includeClosed && u.Status == AccountStatus.Closed)));

        if (departmentIds is not null)
        {
            users = users.Where(u => u.DepartmentId != null && departmentIds.Contains(u.DepartmentId.Value));
        }

        return await users
            .OrderBy(u => u.FirstName)
            .ThenBy(u => u.LastName)
                        .Select(u => new ReportScopePerson(
                u.Id,
                u.FirstName,
                u.LastName,
                u.Title,
                u.DepartmentId,
                u.Department != null ? u.Department.Name : null,
                u.Status,
                u.ChosenStatus))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ReportDepartmentRow>> GetReportDepartmentsAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        return await context.Departments
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(d => d.CompanyId == companyId)
            .OrderBy(d => d.Name)
            .Select(d => new ReportDepartmentRow(
                d.Id,
                d.Name,
                d.ManagerId,
                d.Manager != null ? d.Manager.FirstName + " " + d.Manager.LastName : null))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MeetingStatsRow>> GetMeetingStatsBetweenAsync(
        Guid companyId, DateTime fromUtc, DateTime toUtc, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        var rows = await context.Meetings
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(m => m.CompanyId == companyId
                        && m.StartedAt < toUtc
                        && (m.EndedAt == null || m.EndedAt > fromUtc))
            .Select(m => new
            {
                m.Id,
                m.Title,
                m.StartedAt,
                m.EndedAt,
                m.Capacity,
                // Gerçekten katılanlar: odaya en az bir kez bağlananlar
                AttendedCount = m.Participants.Count(p => p.FirstJoinedAt != null)
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(r => new MeetingStatsRow(r.Id, r.Title, r.StartedAt, r.EndedAt ?? nowUtc, r.Capacity, r.AttendedCount))
            .ToList();
    }

    public async Task<PendingLeaveCounts> GetPendingLeaveCountsAsync(
        Guid companyId, IReadOnlyCollection<Guid>? userIds, CancellationToken cancellationToken = default)
    {
        var leaves = context.LeaveRequests
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(l => l.CompanyId == companyId
                        && (l.Status == LeaveStatus.PendingManager || l.Status == LeaveStatus.PendingHumanResources));

        if (userIds is not null)
        {
            leaves = leaves.Where(l => userIds.Contains(l.UserId));
        }

        var counts = await leaves
            .GroupBy(l => l.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        return new PendingLeaveCounts(
            counts.Where(c => c.Status == LeaveStatus.PendingManager).Sum(c => c.Count),
            counts.Where(c => c.Status == LeaveStatus.PendingHumanResources).Sum(c => c.Count));
    }

    public async Task<IReadOnlyList<ReportTaskRow>> GetTasksForReportAsync(
        Guid companyId, Guid userId, DateOnly from, DateOnly to, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default)
    {
        // Görevlerim'de görünenler: kişisel görevler ve toplantı bittikten sonra kişiye geçen toplantı görevleri
        return await context.WorkTasks
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(t => t.CompanyId == companyId
                        && t.AssigneeId == userId
                        && (t.Kind == WorkTaskKind.Personal || t.ReleasedAt != null)
                        && ((t.DueDate >= from && t.DueDate <= to)
                            || (t.CompletedAt != null && t.CompletedAt >= fromUtc && t.CompletedAt < toUtc)))
            .OrderBy(t => t.DueDate)
            .Select(t => new ReportTaskRow(t.Id, t.Title, t.DueDate, t.Status, t.CompletedAt))
            .ToListAsync(cancellationToken);
    }



    public async Task<IReadOnlyList<ReportPersonTaskRow>> GetTaskRowsForPeopleAsync(
        Guid companyId, IReadOnlyCollection<Guid> userIds, DateTime fromUtc, DateTime toUtc, DateOnly today,
        CancellationToken cancellationToken = default)
    {
        // Görevlerim'de görünenler (GetTasksForReportAsync ile aynı kural); sadece sayım için gereken alanlar
        return await context.WorkTasks
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(t => t.CompanyId == companyId
                        && userIds.Contains(t.AssigneeId)
                        && (t.Kind == WorkTaskKind.Personal || t.ReleasedAt != null)
                        && ((t.Status == WorkTaskStatus.Done && t.CompletedAt >= fromUtc && t.CompletedAt < toUtc)
                            || (t.Status == WorkTaskStatus.ToDo && t.DueDate < today)))
            .Select(t => new ReportPersonTaskRow(t.AssigneeId, t.DueDate, t.Status, t.CompletedAt))
            .ToListAsync(cancellationToken);
    }



    public async Task<IReadOnlyList<LedgerPersonRow>> GetLedgerPeopleAsync(
        Guid companyId, IReadOnlyCollection<Guid>? userIds, Guid? departmentId, CancellationToken cancellationToken = default)
    {
        var users = context.Users
            .Where(u => u.CompanyId == companyId && u.Status != AccountStatus.Draft);

        if (userIds is not null)
        {
            users = users.Where(u => userIds.Contains(u.Id));
        }

        if (departmentId is Guid id)
        {
            users = users.Where(u => u.DepartmentId == id);
        }

        return await users
            .OrderBy(u => u.FirstName)
            .ThenBy(u => u.LastName)
            .Select(u => new LedgerPersonRow(
                u.Id,
                u.FirstName,
                u.LastName,
                u.Title,
                u.Department != null ? u.Department.Name : null,
                u.Status,
                u.CreatedAt,
                u.Profile != null ? u.Profile.StartDate : null,
                u.Profile != null ? u.Profile.NationalId : null))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<LedgerLeaveRow>> GetLedgerLeavesAsync(
        Guid companyId, IReadOnlyCollection<Guid> userIds, int year, CancellationToken cancellationToken = default)
    {
        var yearStart = new DateOnly(year, 1, 1);
        var yearEnd = new DateOnly(year, 12, 31);

        return await context.LeaveRequests
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(l => l.CompanyId == companyId
                        && userIds.Contains(l.UserId)
                        && l.Type == LeaveType.Annual
                        && l.Status == LeaveStatus.Approved
                        && l.StartDate >= yearStart
                        && l.StartDate <= yearEnd)
            .OrderBy(l => l.StartDate)
            .Select(l => new LedgerLeaveRow(
                l.UserId,
                l.StartDate,
                l.EndDate,
                l.HalfDay,
                l.Days,
                // Son onay: İK onayı (yöneticisi olmayan kişide tek onay)
                l.History
                    .Where(h => h.Action == LeaveAction.HumanResourcesApproved || h.Action == LeaveAction.ManagerApproved)
                    .OrderByDescending(h => h.CreatedAt)
                    .Select(h => (DateTime?)h.CreatedAt)
                    .FirstOrDefault(),
                l.History
                    .Where(h => h.Action == LeaveAction.HumanResourcesApproved || h.Action == LeaveAction.ManagerApproved)
                    .OrderByDescending(h => h.CreatedAt)
                    .Select(h => h.ActorName)
                    .FirstOrDefault()))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<LedgerAdjustmentRow>> GetLedgerAdjustmentsAsync(
        Guid companyId, IReadOnlyCollection<Guid> userIds, int year, CancellationToken cancellationToken = default)
    {
        return await context.LeaveBalanceAdjustments
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(a => a.CompanyId == companyId && userIds.Contains(a.UserId) && a.Year == year)
            .OrderBy(a => a.CreatedAt)
            .Select(a => new LedgerAdjustmentRow(a.UserId, a.Days, a.Reason, a.AdjustedByName, a.CreatedAt))
            .ToListAsync(cancellationToken);
    }


}