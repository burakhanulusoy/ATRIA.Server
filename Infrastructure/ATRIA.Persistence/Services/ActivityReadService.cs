using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Enums;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ATRIA.Persistence.Services;

// Şirket filtresi kapatılır (arka plan, token yok). Soft delete filtresi çalışmaya devam eder.
public class ActivityReadService(AppDbContext context) : IActivityReadService
{
    public async Task<IReadOnlyList<OpenActivitySession>> GetOpenSessionsAsync(CancellationToken cancellationToken = default)
    {
        var events = context.ActivityEvents.IgnoreQueryFilters([QueryFilterNames.Company]);

        // Kişinin EN SON kaydı: kendisinden sonra aynı kişiye ait kayıt yok. Bu son kayıt "çıktı" değilse oturum açık.
        // (UserId, OccurredAt) dizini bu sorguyu hızlı yapar. Sunucu açılışında bir kez çalışır.
        List<OpenActivitySession> sessions = await events
            .Where(e => e.State != ActivityState.Offline)
            .Where(e => !events.Any(later => later.UserId == e.UserId && later.OccurredAt > e.OccurredAt))
            .Select(e => new OpenActivitySession(e.UserId, e.CompanyId))
            .ToListAsync(cancellationToken);

        // Aynı anda iki kaydı olan kişi iki kez gelebilir
        return sessions.DistinctBy(s => s.UserId).ToList();
    }

    public async Task<IReadOnlyDictionary<Guid, int>> GetAwayAfterMinutesByCompanyAsync(CancellationToken cancellationToken = default)
    {
        // Company bir BaseEntity: şirket filtresi yok, sadece silinmemiş şirketler gelir
        return await context.Companies
            .AsNoTracking()
            .ToDictionaryAsync(c => c.Id, c => c.AwayAfterMinutes, cancellationToken);
    }
}