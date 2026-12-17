using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace ATRIA.Persistence.Services;

// İşlem kaydı ekranının sorguları. Şirket filtresi AppDbContext'te (sadece giriş yapanın şirketi).
// Sıralama zaman ve numaraya göre: (CompanyId, OccurredAt) indeksi kullanılır.
public class AuditLogReadService(AppDbContext context) : IAuditLogReadService
{
    public async Task<(List<AuditLogListRow> Rows, int TotalCount)> GetPageAsync(AuditLogQueryFilter filter, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        IQueryable<AuditLog> query = ApplyFilter(context.AuditLogs.AsNoTracking(), filter);

        int totalCount = await query.CountAsync(cancellationToken);

        List<AuditLogListRow> rows = await query
            .OrderByDescending(a => a.OccurredAt)
            .ThenByDescending(a => a.Number)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AuditLogListRow(
                a.Id,
                a.Number,
                a.OccurredAt,
                a.EventCode,
                a.Category,
                a.Severity,
                a.ActorKind,
                a.ActorUserId,
                a.ActorName,
                a.ActorRole,
                a.TargetType,
                a.TargetId,
                a.TargetName,
                a.TargetDetail,
                a.Summary,
                a.IpAddress))
            .ToListAsync(cancellationToken);

        return (rows, totalCount);
    }

    public async Task<AuditLog?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.AuditLogs
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
    }

    public async Task<int> CountAsync(AuditLogQueryFilter filter, CancellationToken cancellationToken = default)
    {
        return await ApplyFilter(context.AuditLogs.AsNoTracking(), filter).CountAsync(cancellationToken);
    }

    public async Task<List<AuditLog>> GetForExportAsync(AuditLogQueryFilter filter, CancellationToken cancellationToken = default)
    {
        return await ApplyFilter(context.AuditLogs.AsNoTracking(), filter)
            .OrderByDescending(a => a.OccurredAt)
            .ThenByDescending(a => a.Number)
            .ToListAsync(cancellationToken);
    }


    public async Task<List<AuditLogStatRow>> GetStatRowsAsync(DateTime fromUtc, DateTime toUtc, AuditCategory? category, CancellationToken cancellationToken = default)
    {
        string loginCode = AuditEvents.LoginSucceeded.Code;
        IQueryable<AuditLog> query = context.AuditLogs
            .AsNoTracking()
            .Where(a => a.OccurredAt >= fromUtc && a.OccurredAt < toUtc && a.EventCode != loginCode);

        if (category.HasValue)
        {
            query = query.Where(a => a.Category == category.Value);
        }

        return await query
            .Select(a => new AuditLogStatRow(
                a.OccurredAt,
                a.EventCode,
                a.Category,
                a.Severity,
                a.ActorKind,
                a.ActorUserId,
                a.ActorName,
                a.ActorRole,
                a.TargetId,
                a.TargetName,
                a.IpAddress,
                a.Device))
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountEventAsync(string eventCode, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default)
    {
        return await context.AuditLogs
            .AsNoTracking()
            .CountAsync(a => a.EventCode == eventCode && a.OccurredAt >= fromUtc && a.OccurredAt < toUtc, cancellationToken);
    }

    public async Task<List<AuditLog>> GetLatestBySeverityAsync(AuditSeverity severity, DateTime sinceUtc, int count, CancellationToken cancellationToken = default)
    {
        return await context.AuditLogs
            .AsNoTracking()
            .Where(a => a.Severity == severity && a.OccurredAt >= sinceUtc)
            .OrderByDescending(a => a.OccurredAt)
            .ThenByDescending(a => a.Number)
            .Take(count)
            .ToListAsync(cancellationToken);
    }

    public async Task<DateTime?> GetLastTimeByIpAsync(string eventCode, IPAddress ipAddress, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default)
    {
        // (IpAddress, OccurredAt) indeksi kullanılır
        return await context.AuditLogs
            .AsNoTracking()
            .Where(a => a.EventCode == eventCode && a.IpAddress == ipAddress && a.OccurredAt >= fromUtc && a.OccurredAt < toUtc)
            .MaxAsync(a => (DateTime?)a.OccurredAt, cancellationToken);
    }

    // Liste ve Excel'in ortak süzgeci (4c Excel de bunu kullanacak)
    private static IQueryable<AuditLog> ApplyFilter(IQueryable<AuditLog> query, AuditLogQueryFilter filter)
    {
        query = query.Where(a => a.OccurredAt >= filter.FromUtc && a.OccurredAt < filter.ToUtc);

        if (!filter.IncludeLogins)
        {
            string loginCode = AuditEvents.LoginSucceeded.Code;
            query = query.Where(a => a.EventCode != loginCode);
        }

        if (filter.Category.HasValue)
        {
            query = query.Where(a => a.Category == filter.Category.Value);
        }

        if (filter.Severity.HasValue)
        {
            query = query.Where(a => a.Severity == filter.Severity.Value);
        }

        if (filter.ActorUserId.HasValue)
        {
            query = query.Where(a => a.ActorUserId == filter.ActorUserId.Value);
        }

        if (filter.ActorKind.HasValue)
        {
            query = query.Where(a => a.ActorKind == filter.ActorKind.Value);
        }

        if (filter.TargetId.HasValue)
        {
            query = query.Where(a => a.TargetId == filter.TargetId.Value);
        }

        if (filter.IpAddress is not null)
        {
            query = query.Where(a => a.IpAddress == filter.IpAddress);
        }

        // Metin araması (ILIKE, kişiler listesindeki gibi "%" ve "_" kaçışlı), başlığı uyan olaylar ve kayıt numarası
        if (filter.Search is not null)
        {
            string escaped = filter.Search.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
            string pattern = $"%{escaped}%";
            List<string> eventCodes = filter.SearchEventCodes;
            long? number = filter.SearchNumber;

            query = query.Where(a =>
                EF.Functions.ILike(a.ActorName, pattern, "\\")
                || EF.Functions.ILike(a.TargetName, pattern, "\\")
                || (a.TargetDetail != null && EF.Functions.ILike(a.TargetDetail, pattern, "\\"))
                || (a.Summary != null && EF.Functions.ILike(a.Summary, pattern, "\\"))
                || EF.Functions.ILike(a.EventCode, pattern, "\\")
                || eventCodes.Contains(a.EventCode)
                || (number != null && a.Number == number));
        }

        return query;
    }
}