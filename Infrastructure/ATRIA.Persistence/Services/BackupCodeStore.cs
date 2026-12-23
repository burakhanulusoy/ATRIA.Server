using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Entities;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ATRIA.Persistence.Services;

// Yedek kodlar tablosu. Şirket filtresi yok (BaseEntity); sorgular hep kişiyle sınırlı.
public class BackupCodeStore(AppDbContext context) : IBackupCodeStore
{
    public void AddRange(IEnumerable<BackupCode> codes)
    {
        context.BackupCodes.AddRange(codes);
    }

    public async Task<IReadOnlyList<BackupCode>> GetConfirmedAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await context.BackupCodes
            .Where(c => c.UserId == userId && c.ConfirmedAt != null && c.RevokedAt == null)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<BackupCode>> GetPendingAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await context.BackupCodes
            .Where(c => c.UserId == userId && c.ConfirmedAt == null && c.RevokedAt == null)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> TryMarkUsedAsync(Guid id, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        int updated = await context.BackupCodes
            .Where(c => c.Id == id && c.UsedAt == null && c.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(c => c.UsedAt, (DateTime?)nowUtc), cancellationToken);

        return updated == 1;
    }
}