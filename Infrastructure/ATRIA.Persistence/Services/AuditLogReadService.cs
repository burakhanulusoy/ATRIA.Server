using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;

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