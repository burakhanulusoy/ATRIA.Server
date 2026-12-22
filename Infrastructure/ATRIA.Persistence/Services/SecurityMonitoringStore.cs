using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace ATRIA.Persistence.Services;

// Güvenlik sayfasının sorguları (Y2). Şirket filtresi bilerek KAPALI: uygulama sahibi bütün şirketlerin SAYILARINI görür.
// Sayım veritabanında yapılır (GROUP BY); kişi adı gibi alanlar hiç okunmaz. İndeks: (EventCode, OccurredAt).
public class SecurityMonitoringStore(AppDbContext context) : ISecurityMonitoringStore
{
    public async Task<IReadOnlyList<SecurityHourlyRow>> GetHourlyCountsAsync(IReadOnlyCollection<string> eventCodes, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default)
    {
        var rows = await Logs(eventCodes, fromUtc, toUtc)
            .GroupBy(a => new { a.EventCode, a.CompanyId, a.OccurredAt.Date, a.OccurredAt.Hour })
            .Select(g => new { g.Key.EventCode, g.Key.CompanyId, g.Key.Date, g.Key.Hour, Count = g.Count() })
            .ToListAsync(cancellationToken);

        return rows
            .Select(r => new SecurityHourlyRow(
                r.EventCode,
                r.CompanyId,
                DateTime.SpecifyKind(r.Date, DateTimeKind.Utc).AddHours(r.Hour),
                r.Count))
            .ToList();
    }

    public async Task<IReadOnlyDictionary<string, int>> GetTotalsAsync(IReadOnlyCollection<string> eventCodes, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default)
    {
        return await Logs(eventCodes, fromUtc, toUtc)
            .GroupBy(a => a.EventCode)
            .Select(g => new { EventCode = g.Key, Count = g.Count() })
            .ToDictionaryAsync(r => r.EventCode, r => r.Count, cancellationToken);
    }

    public async Task<IReadOnlyList<SecurityIpRow>> GetTopIpsAsync(IReadOnlyCollection<string> eventCodes, DateTime fromUtc, DateTime toUtc, int count, CancellationToken cancellationToken = default)
    {
        string failedCode = AuditEvents.LoginFailed.Code;
        string lockedCode = AuditEvents.AccountLocked.Code;
        string rateLimitedCode = AuditEvents.RateLimited.Code;
        string botCheckCode = AuditEvents.BotCheckFailed.Code;

        var rows = await Logs(eventCodes, fromUtc, toUtc)
            .Where(a => a.IpAddress != null)
            .GroupBy(a => a.IpAddress!)
            .Select(g => new
            {
                IpAddress = g.Key,
                TotalCount = g.Count(),
                FailedLoginCount = g.Count(a => a.EventCode == failedCode),
                AccountLockedCount = g.Count(a => a.EventCode == lockedCode),
                RateLimitedCount = g.Count(a => a.EventCode == rateLimitedCode),
                BotCheckFailedCount = g.Count(a => a.EventCode == botCheckCode),
                LastEventAt = g.Max(a => a.OccurredAt)
            })
            .OrderByDescending(r => r.TotalCount)
            .ThenByDescending(r => r.LastEventAt)
            .Take(count)
            .ToListAsync(cancellationToken);

        return rows
            .Select(r => new SecurityIpRow(
                r.IpAddress,
                r.TotalCount,
                r.FailedLoginCount,
                r.AccountLockedCount,
                r.RateLimitedCount,
                r.BotCheckFailedCount,
                r.LastEventAt))
            .ToList();
    }

    public async Task<IReadOnlyList<SecurityIpActivityRow>> GetIpActivityAsync(IReadOnlyCollection<string> eventCodes, IPAddress ipAddress, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default)
    {
        var rows = await Logs(eventCodes, fromUtc, toUtc)
            .Where(a => a.IpAddress == ipAddress)
            .GroupBy(a => new { a.EventCode, a.TargetId, a.CompanyId })
            .Select(g => new
            {
                g.Key.EventCode,
                g.Key.TargetId,
                g.Key.CompanyId,
                Count = g.Count(),
                FirstAt = g.Min(a => a.OccurredAt),
                LastAt = g.Max(a => a.OccurredAt)
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(r => new SecurityIpActivityRow(r.EventCode, r.TargetId, r.CompanyId, r.Count, r.FirstAt, r.LastAt))
            .ToList();
    }

    public async Task<IReadOnlyList<SecurityCriticalRow>> GetCriticalRowsAsync(IReadOnlyCollection<string> eventCodes, DateTime fromUtc, DateTime toUtc, int count, CancellationToken cancellationToken = default)
    {
        return await Logs(eventCodes, fromUtc, toUtc)
            .Where(a => a.Severity == AuditSeverity.Critical)
            .OrderByDescending(a => a.OccurredAt)
            .Take(count)
            .Select(a => new SecurityCriticalRow(a.EventCode, a.CompanyId, a.IpAddress, a.OccurredAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, string>> GetCompanyNamesAsync(CancellationToken cancellationToken = default)
    {
        return await context.Companies
            .Select(c => new { c.Id, c.Name })
            .ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
    }

    private IQueryable<AuditLog> Logs(IReadOnlyCollection<string> eventCodes, DateTime fromUtc, DateTime toUtc)
    {
        return context.AuditLogs
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(a => eventCodes.Contains(a.EventCode) && a.OccurredAt >= fromUtc && a.OccurredAt < toUtc);
    }
}