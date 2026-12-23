using ATRIA.Application.Contracts.Persistence;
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
}