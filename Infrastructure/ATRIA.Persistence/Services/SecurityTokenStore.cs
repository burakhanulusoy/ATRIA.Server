using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ATRIA.Persistence.Services;

// Tek kullanımlık güvenlik biletleri. Şirket filtresi yok (BaseEntity); bilet özetiyle ya da kişiyle aranır.
public class SecurityTokenStore(AppDbContext context) : ISecurityTokenStore
{
    public void Add(SecurityToken token)
    {
        context.SecurityTokens.Add(token);
    }

    public async Task<SecurityToken?> GetValidAsync(string tokenHash, SecurityTokenPurpose purpose, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        return await context.SecurityTokens
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash && t.Purpose == purpose &&
                                      t.UsedAt == null && t.RevokedAt == null && t.ExpiresAt > nowUtc, cancellationToken);
    }

    public async Task RevokeActiveAsync(Guid userId, SecurityTokenPurpose purpose, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        await context.SecurityTokens
            .Where(t => t.UserId == userId && t.Purpose == purpose && t.UsedAt == null && t.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.RevokedAt, (DateTime?)nowUtc), cancellationToken);
    }

    public async Task<int> DeleteExpiredBeforeAsync(DateTime beforeUtc, CancellationToken cancellationToken = default)
    {
        return await context.SecurityTokens
            .IgnoreQueryFilters()
            .Where(t => t.ExpiresAt < beforeUtc)
            .ExecuteDeleteAsync(cancellationToken);
    }


    public async Task<int> DeleteExpiredRefreshTokensAsync(DateTime beforeUtc, CancellationToken cancellationToken = default)
    {
        return await context.RefreshTokens
            .IgnoreQueryFilters()
            .Where(t => t.ExpiresAt < beforeUtc)
            .ExecuteDeleteAsync(cancellationToken);
    }








}