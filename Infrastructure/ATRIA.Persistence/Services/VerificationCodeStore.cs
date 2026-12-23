using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace ATRIA.Persistence.Services;

// Doğrulama kodları tablosu. Şirket filtresi yok (BaseEntity); sorgular hep kişiyle ya da IP'yle sınırlı.
// ExecuteUpdateAsync / ExecuteDeleteAsync doğrudan SQL'dir, SaveChanges'ten (interceptor'dan) geçmez:
// geçersiz kılma anında olur, temizlikte satırlar gerçekten silinir.
public class VerificationCodeStore(AppDbContext context) : IVerificationCodeStore
{
    public void Add(VerificationCode code)
    {
        context.VerificationCodes.Add(code);
    }

    public async Task<VerificationCode?> GetActiveAsync(Guid userId, VerificationPurpose purpose, CancellationToken cancellationToken = default)
    {
        return await context.VerificationCodes
            .Where(c => c.UserId == userId && c.Purpose == purpose && c.UsedAt == null && c.InvalidatedAt == null)
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<DateTime?> GetLastSentAtAsync(Guid userId, VerificationPurpose purpose, CancellationToken cancellationToken = default)
    {
        return await context.VerificationCodes
            .Where(c => c.UserId == userId && c.Purpose == purpose)
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => (DateTime?)c.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<int> CountSentSinceAsync(Guid userId, VerificationChannel channel, DateTime sinceUtc, CancellationToken cancellationToken = default)
    {
        return await context.VerificationCodes
            .CountAsync(c => c.UserId == userId && c.Channel == channel && c.CreatedAt >= sinceUtc, cancellationToken);
    }

    public async Task<int> CountUsersFromIpSinceAsync(IPAddress ipAddress, DateTime sinceUtc, CancellationToken cancellationToken = default)
    {
        return await context.VerificationCodes
                       .Where(c => c.IpAddress == ipAddress && c.CreatedAt >= sinceUtc &&
                        c.Purpose != VerificationPurpose.LoginSms && c.Purpose != VerificationPurpose.LoginEmail)
            .Select(c => c.UserId)
            .Distinct()
            .CountAsync(cancellationToken);
    }

    public async Task InvalidateActiveAsync(Guid userId, VerificationPurpose purpose, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        await context.VerificationCodes
            .Where(c => c.UserId == userId && c.Purpose == purpose && c.UsedAt == null && c.InvalidatedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(c => c.InvalidatedAt, (DateTime?)nowUtc), cancellationToken);
    }

    public async Task<int> DeleteOlderThanAsync(DateTime beforeUtc, CancellationToken cancellationToken = default)
    {
        return await context.VerificationCodes
            .IgnoreQueryFilters()
            .Where(c => c.CreatedAt < beforeUtc)
            .ExecuteDeleteAsync(cancellationToken);
    }
}