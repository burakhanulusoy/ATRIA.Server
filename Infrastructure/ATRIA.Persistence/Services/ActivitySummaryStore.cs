using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Entities;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ATRIA.Persistence.Services;

// ExecuteDeleteAsync / ExecuteUpdateAsync: doğrudan SQL. SaveChanges'ten geçmediği için soft delete
// interceptor'ı devreye girmez; satırlar GERÇEKTEN silinir (KVKK). Bütün filtreler kapatılır, şirket elle verilir.
public class ActivitySummaryStore(AppDbContext context) : IActivitySummaryStore
{
    public async Task ReplaceDayAsync(
        Guid companyId, DateOnly date, IReadOnlyList<ActivityDailySummary> summaries, CancellationToken cancellationToken = default)
    {
        // Silme ve yazma tek işlem: yarıda kesilirse o gün eski haliyle kalır, gece işi tekrar dener
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        await context.ActivityDailySummaries
            .IgnoreQueryFilters()
            .Where(s => s.CompanyId == companyId && s.Date == date)
            .ExecuteDeleteAsync(cancellationToken);

        if (summaries.Count > 0)
        {
            context.ActivityDailySummaries.AddRange(summaries);
            await context.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task MarkSummarizedThroughAsync(Guid companyId, DateOnly date, CancellationToken cancellationToken = default)
    {
        await context.Companies
            .IgnoreQueryFilters()
            .Where(c => c.Id == companyId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(c => c.ActivitySummarizedThrough, (DateOnly?)date), cancellationToken);
    }

    public async Task<(int Events, int Summaries)> DeleteExpiredAsync(
        Guid companyId, DateTime eventsBeforeUtc, DateOnly summariesBefore, CancellationToken cancellationToken = default)
    {
        int events = await context.ActivityEvents
            .IgnoreQueryFilters()
            .Where(e => e.CompanyId == companyId && e.OccurredAt < eventsBeforeUtc)
            .ExecuteDeleteAsync(cancellationToken);

        int summaries = await context.ActivityDailySummaries
            .IgnoreQueryFilters()
            .Where(s => s.CompanyId == companyId && s.Date < summariesBefore)
            .ExecuteDeleteAsync(cancellationToken);

        return (events, summaries);
    }
}