using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Enums;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ATRIA.Persistence.Services;

// Şirket filtresi kapatılır, şirket ELLE verilir (soft delete filtresi çalışmaya devam eder).
public class CallReadService(AppDbContext context) : ICallReadService
{
    public async Task<Guid?> GetCallCompanyIdAsync(Guid callId, CancellationToken cancellationToken = default)
    {
        // Webhook token'sız gelir: sadece şirket Id'si okunur, başka veri değil
        return await context.Calls
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(c => c.Id == callId)
            .Select(c => (Guid?)c.CompanyId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlySet<Guid>> GetUsersInCallAsync(Guid companyId, IReadOnlyCollection<Guid>? userIds, CancellationToken cancellationToken = default)
    {
        var activeCalls = context.Calls
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(c => c.CompanyId == companyId && c.Status == CallStatus.Active);

        // Her görüşmenin iki tarafı
        List<Guid> ids = await activeCalls.Select(c => c.CallerId)
            .Concat(activeCalls.Select(c => c.CalleeId))
            .ToListAsync(cancellationToken);

        if (userIds is not null)
        {
            ids = ids.Where(id => userIds.Contains(id)).ToList();
        }

        return ids.ToHashSet();
    }
}