using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Entities;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ATRIA.Persistence.Services;

// Yapay zekâ masrafları tablosu. Şirket filtresi yok: masrafları sadece uygulama sahibi görür, şirket ekranlarında kullanılmaz.
public class AiUsageStore(AppDbContext context) : IAiUsageStore
{
    public async Task AddAndSaveAsync(AiUsageRecord record, CancellationToken cancellationToken = default)
    {
        context.AiUsageRecords.Add(record);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, decimal>> GetTotalsByKeyAsync(CancellationToken cancellationToken = default)
    {
        return await context.AiUsageRecords
            .Where(r => r.ApiKeyId != null)
            .GroupBy(r => r.ApiKeyId!.Value)
            .Select(g => new { KeyId = g.Key, Total = g.Sum(r => r.CostUsd) })
            .ToDictionaryAsync(t => t.KeyId, t => t.Total, cancellationToken);
    }

    public async Task<decimal> GetTotalAsync(Guid? companyId, DateTime fromUtc, CancellationToken cancellationToken = default)
    {
        return await context.AiUsageRecords
            .Where(r => r.CreatedAt >= fromUtc && (companyId == null || r.CompanyId == companyId))
            .SumAsync(r => r.CostUsd, cancellationToken);
    }

    public async Task<(decimal Total, int DayCount)> GetSpentDaysAsync(
        Guid companyId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default)
    {
        IQueryable<AiUsageRecord> records = context.AiUsageRecords
            .Where(r => r.CompanyId == companyId && r.CreatedAt >= fromUtc && r.CreatedAt < toUtc && r.CostUsd > 0);

        decimal total = await records.SumAsync(r => r.CostUsd, cancellationToken);

        // Türkiye hep UTC+3: gece yarısı sınırı doğru güne düşsün
        int dayCount = await records.Select(r => r.CreatedAt.AddHours(3).Date).Distinct().CountAsync(cancellationToken);

        return (total, dayCount);
    }

    public async Task<IReadOnlyList<AiCostRow>> GetCostRowsAsync(
        DateTime fromUtc, DateTime toUtc, Guid? companyId = null, CancellationToken cancellationToken = default)
    {
        // Toplama veritabanında yapılır: ayda on binlerce istek olsa da birkaç yüz satır gelir
        var groups = await context.AiUsageRecords
            .Where(r => r.CreatedAt >= fromUtc && r.CreatedAt < toUtc && (companyId == null || r.CompanyId == companyId))
            .GroupBy(r => new { r.CompanyId, r.Job, r.Model, r.ApiKeyId, r.ApiKeyName, Day = r.CreatedAt.AddHours(3).Date })
            .Select(g => new
            {
                g.Key.CompanyId,
                g.Key.Job,
                g.Key.Model,
                g.Key.ApiKeyId,
                g.Key.ApiKeyName,
                g.Key.Day,
                RequestCount = g.Count(),
                CostUsd = g.Sum(r => r.CostUsd)
            })
            .ToListAsync(cancellationToken);

        return groups
            .Select(g => new AiCostRow(
                g.CompanyId, g.Job, g.Model, g.ApiKeyId, g.ApiKeyName, DateOnly.FromDateTime(g.Day), g.RequestCount, g.CostUsd))
            .ToList();
    }

    public async Task<DateTime?> GetFirstRecordAtAsync(CancellationToken cancellationToken = default)
    {
        return await context.AiUsageRecords.MinAsync(r => (DateTime?)r.CreatedAt, cancellationToken);
    }
}