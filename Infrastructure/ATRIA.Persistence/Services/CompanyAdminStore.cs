using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ATRIA.Persistence.Services;

// Uygulama sahibinin şirketler ekranı ve abonelik gece işi (O2). Şirket koşulu her sorguda ELLE yazılır.
public class CompanyAdminStore(AppDbContext context) : ICompanyAdminStore
{
    public async Task<IReadOnlyList<CompanyAdminRow>> GetCompanyRowsAsync(CancellationToken cancellationToken = default)
    {
        Guid? managerRoleId = await FindManagerRoleIdAsync(cancellationToken);

        // Tek SQL: koltuk sayısı ve müdürün adı alt sorgu olarak, şirket başına ayrı sorgu yok
        return await context.Companies
            .OrderBy(c => c.Name)
            .Select(c => new CompanyAdminRow(
                c.Id,
                c.Name,
                c.Code,
                c.Sector,
                c.Status,
                c.Plan,
                c.SubscriptionEndDate,
                c.UserLimit,
                c.CreatedAt,
                context.Users.Count(u => u.CompanyId == c.Id
                    && (u.Status == AccountStatus.Active || u.Status == AccountStatus.PendingFirstLogin)),
                context.Users
                    .Where(u => u.CompanyId == c.Id
                        && (u.Status == AccountStatus.Active || u.Status == AccountStatus.PendingFirstLogin)
                        && context.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == managerRoleId))
                    .OrderBy(u => u.CreatedAt)
                    .Select(u => u.FirstName + " " + u.LastName)
                                       .FirstOrDefault(),
                context.Users.Any(u => u.CompanyId == c.Id
                    && u.SecuredAt != null
                    && (u.Status == AccountStatus.Active || u.Status == AccountStatus.PendingFirstLogin)
                    && context.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == managerRoleId))))
            .ToListAsync(cancellationToken);
    }

    public async Task<CompanyManagerRow?> GetFirstManagerAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        Guid? managerRoleId = await FindManagerRoleIdAsync(cancellationToken);

        return await context.Users
            .Where(u => u.CompanyId == companyId
                && (u.Status == AccountStatus.Active || u.Status == AccountStatus.PendingFirstLogin)
                && context.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == managerRoleId))
            .OrderBy(u => u.CreatedAt)
            .Select(u => new CompanyManagerRow(
                u.Id,
                u.FirstName + " " + u.LastName,
                u.LoginName,
                u.Email ?? string.Empty,
                u.Status,
                u.LastLoginAt,
                u.PhoneNumber,
                u.SecuredAt))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<ManagerSecurityRow> GetManagerSecurityAsync(Guid companyId, Guid managerId, CancellationToken cancellationToken = default)
    {
        string reportCode = AuditEvents.SuspiciousActivityReported.Code;
        string emailCode = AuditEvents.EmailChanged.Code;
        string resentCode = AuditEvents.ManagerCredentialsResent.Code;

        // Uygulama sahibinin şirketi yok: işlem kaydının şirket filtresi kapatılır, şirket ELLE yazılır
        IQueryable<AuditLog> logs = context.AuditLogs
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(a => a.CompanyId == companyId && a.TargetId == managerId);

        AuditLog? report = await logs
            .Where(a => a.EventCode == reportCode)
            .OrderByDescending(a => a.OccurredAt)
            .FirstOrDefaultAsync(cancellationToken);

        DateTime? resentAt = await logs
            .Where(a => a.EventCode == resentCode)
            .MaxAsync(a => (DateTime?)a.OccurredAt, cancellationToken);

        DateTime? emailChangedAt = await logs
            .Where(a => a.EventCode == emailCode
                && a.ActorUserId != null
                && a.ActorUserId != managerId
                && (resentAt == null || a.OccurredAt > resentAt))
            .MaxAsync(a => (DateTime?)a.OccurredAt, cancellationToken);

        return new ManagerSecurityRow(report, emailChangedAt);
    }

    public async Task<IReadOnlyList<UserContactRow>> GetManagerContactsAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        Guid? managerRoleId = await FindManagerRoleIdAsync(cancellationToken);

        return await context.Users
            .Where(u => u.CompanyId == companyId
                && (u.Status == AccountStatus.Active || u.Status == AccountStatus.PendingFirstLogin)
                && context.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == managerRoleId))
            .OrderBy(u => u.CreatedAt)
            .Select(u => new UserContactRow(u.Id, u.FirstName + " " + u.LastName, u.Email ?? string.Empty))
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> HasActiveUserAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        return await context.Users.AnyAsync(u => u.CompanyId == companyId && u.Status == AccountStatus.Active, cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> EndAllSessionsAsync(Guid companyId, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        List<Guid> userIds = await context.Users
            .Where(u => u.CompanyId == companyId)
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

        if (userIds.Count == 0)
        {
            return userIds;
        }

        // 1) Açık refresh token'lar iptal: kimse yeni access token alamaz (tek UPDATE)
        await context.RefreshTokens
            .Where(t => userIds.Contains(t.UserId) && t.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.RevokedAt, nowUtc), cancellationToken);

        // 2) Güvenlik damgaları: herkese AYRI yeni damga (gen_random_uuid her satırda yeniden üretilir).
        //    Elindeki access token'ın damga özeti artık tutmaz; SessionStampValidator en geç 1 dakikada oturumu düşürür.
        //    Identity damgayı metin olarak tutar; biçimi önemli değil, yeter ki değişsin.
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE \"Users\" SET \"SecurityStamp\" = replace(upper(gen_random_uuid()::text), '-', '') WHERE \"CompanyId\" = {companyId}",
            cancellationToken);

        return userIds;
    }

    private async Task<Guid?> FindManagerRoleIdAsync(CancellationToken cancellationToken)
    {
        return await context.Roles
            .Where(r => r.Name == RoleNames.Manager)
            .Select(r => (Guid?)r.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }
}