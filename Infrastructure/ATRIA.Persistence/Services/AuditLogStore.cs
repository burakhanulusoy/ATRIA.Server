using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Entities;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace ATRIA.Persistence.Services;

// İşlem kaydı tablosu: sadece ekleme ve okuma. Güncelleme ve silmeyi AuditInterceptor zaten engelliyor.
// (YENİ) Tek istisna saklama süresi dolanların silinmesi: ExecuteDeleteAsync doğrudan SQL'dir, SaveChanges'ten
// (yani interceptor'dan) geçmez; satırlar gerçekten silinir (KVKK). Şirket elle verilir, filtreler kapatılır.
public class AuditLogStore(AppDbContext context) : IAuditLogStore
{
    public void Add(AuditLog log)
    {
        context.AuditLogs.Add(log);
    }



    public async Task<int> DeleteExpiredAsync(Guid companyId, DateTime beforeUtc, CancellationToken cancellationToken = default)
    {
        return await context.AuditLogs
            .IgnoreQueryFilters()
            .Where(a => a.CompanyId == companyId && a.OccurredAt < beforeUtc)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<int> DeleteExpiredUnownedAsync(DateTime beforeUtc, CancellationToken cancellationToken = default)
    {
        return await context.AuditLogs
            .IgnoreQueryFilters()
            .Where(a => a.CompanyId == null && a.OccurredAt < beforeUtc)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<AuditLog?> GetLatestAsync(string eventCode, Guid targetId, CancellationToken cancellationToken = default)
    {
        return await context.AuditLogs
            .AsNoTracking()
            .Where(a => a.EventCode == eventCode && a.TargetId == targetId)
            .OrderByDescending(a => a.OccurredAt)


            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<AuditLog?> GetLatestByOthersAsync(IReadOnlyCollection<string> eventCodes, Guid targetId, DateTime sinceUtc, CancellationToken cancellationToken = default)
    {
        return await context.AuditLogs
            .AsNoTracking()
            .Where(a => eventCodes.Contains(a.EventCode)
                && a.TargetId == targetId
                && a.OccurredAt >= sinceUtc
                && a.ActorUserId != null
                && a.ActorUserId != targetId)
            .OrderByDescending(a => a.OccurredAt)
            .FirstOrDefaultAsync(cancellationToken);
    }


    public async Task<bool> ExistsSinceAsync(string eventCode, DateTime sinceUtc, Guid? targetId, IPAddress? ipAddress, CancellationToken cancellationToken = default)
    {
        IQueryable<AuditLog> query = context.AuditLogs
            .IgnoreQueryFilters()
            .Where(a => a.EventCode == eventCode && a.OccurredAt >= sinceUtc);

        if (targetId.HasValue)
        {
            query = query.Where(a => a.TargetId == targetId.Value);
        }

        if (ipAddress is not null)
        {
            query = query.Where(a => a.IpAddress == ipAddress);
        }

        return await query.AnyAsync(cancellationToken);
    }
    public async Task<bool> ExistsSinceByActorAsync(string eventCode, DateTime sinceUtc, Guid actorUserId, Guid targetId, CancellationToken cancellationToken = default)
    {
        return await context.AuditLogs
            .IgnoreQueryFilters()
            .AnyAsync(a => a.EventCode == eventCode
                           && a.OccurredAt >= sinceUtc
                           && a.ActorUserId == actorUserId
                           && a.TargetId == targetId, cancellationToken);
    }
    public async Task<AuditIpActivity> GetIpActivityAsync(string eventCode, IPAddress ipAddress, DateTime sinceUtc, CancellationToken cancellationToken = default)
    {
        // (IpAddress, OccurredAt) indeksi bu sorgu için: giriş isteklerinde çalışır, hızlı olmalı.
        IQueryable<AuditLog> query = context.AuditLogs
            .IgnoreQueryFilters()
            .Where(a => a.EventCode == eventCode && a.IpAddress == ipAddress && a.OccurredAt >= sinceUtc);

        int eventCount = await query.CountAsync(cancellationToken);

        int targetCount = await query
            .Where(a => a.TargetId != null)
            .Select(a => a.TargetId)
            .Distinct()
            .CountAsync(cancellationToken);

        return new AuditIpActivity(eventCount, targetCount);
    }
}