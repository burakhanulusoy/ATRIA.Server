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
            .Select(p => new { p.UserId, StartAt = p.FirstJoinedAt!.Value, p.IsConnected, p.LastLeftAt, MeetingEndedAt = p.Meeting.EndedAt })
            .ToListAsync(cancellationToken);

        // İlk katılıştan son ayrılışa (15 Aralık 2026 kararı: aradaki çıkışlar ayrıca tutulmaz).
        // Hâlâ bağlıysa toplantının bitişine ya da şimdiye kadar.
        return rows
            .Select(r =>
            {
                DateTime endAt = r.IsConnected
                    ? r.MeetingEndedAt ?? nowUtc
                    : r.LastLeftAt ?? r.MeetingEndedAt ?? nowUtc;
                return new PresenceInterval(r.UserId, r.StartAt, endAt);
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
            .Select(c => new { c.CallerId, c.CalleeId, StartAt = c.AnsweredAt!.Value, c.EndedAt })
            .ToListAsync(cancellationToken);

        // Her görüşmenin iki tarafı ayrı satır
        return rows
            .SelectMany(r => new[]
            {
                new PresenceInterval(r.CallerId, r.StartAt, r.EndedAt ?? nowUtc),
                new PresenceInterval(r.CalleeId, r.StartAt, r.EndedAt ?? nowUtc)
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
            .Select(l => new UserLeaveDay(l.UserId, l.HalfDay))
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
}