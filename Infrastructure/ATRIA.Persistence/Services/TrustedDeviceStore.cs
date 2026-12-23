using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Entities;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ATRIA.Persistence.Services;

// Güvenilen cihazlar tablosu. Şirket filtresi yok (BaseEntity); sorgular hep kişiyle sınırlı.
public class TrustedDeviceStore(AppDbContext context) : ITrustedDeviceStore
{
    public void Add(TrustedDevice device)
    {
        context.TrustedDevices.Add(device);
    }

    public async Task<TrustedDevice?> FindActiveAsync(Guid userId, string tokenHash, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        return await context.TrustedDevices
            .FirstOrDefaultAsync(d => d.UserId == userId && d.TokenHash == tokenHash &&
                                      d.RevokedAt == null && d.ExpiresAt > nowUtc, cancellationToken);
    }

    public async Task<IReadOnlyList<TrustedDevice>> GetActiveAsync(Guid userId, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        return await context.TrustedDevices
            .Where(d => d.UserId == userId && d.RevokedAt == null && d.ExpiresAt > nowUtc)
            .OrderByDescending(d => d.LastUsedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> DeleteInactiveBeforeAsync(DateTime beforeUtc, CancellationToken cancellationToken = default)
    {
        return await context.TrustedDevices
            .IgnoreQueryFilters()
            .Where(d => d.ExpiresAt < beforeUtc || d.RevokedAt < beforeUtc)
            .ExecuteDeleteAsync(cancellationToken);
    }
}