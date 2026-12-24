using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Enums;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ATRIA.Persistence.Services;

public class MorningSummaryStore(AppDbContext context) : IMorningSummaryStore
{
    public async Task<bool> TryMarkSentAsync(Guid companyId, DateOnly today, CancellationToken cancellationToken = default)
    {
        // Koşul ve yazma tek SQL cümlesinde: iki iş aynı anda gelirse biri 0 satır günceller
        return await context.Companies
            .Where(c => c.Id == companyId && (c.MorningSummarySentOn == null || c.MorningSummarySentOn < today))
            .ExecuteUpdateAsync(setters => setters.SetProperty(c => c.MorningSummarySentOn, (DateOnly?)today), cancellationToken) > 0;
    }

    public async Task<IReadOnlyList<MorningRecipientRow>> GetRecipientsAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        return await context.Users
            .Where(u => u.CompanyId == companyId && u.Status == AccountStatus.Active)
            .OrderBy(u => u.FirstName)
            .ThenBy(u => u.LastName)
            .Select(u => new MorningRecipientRow(
                u.Id,
                u.FirstName,
                u.LastName,
                u.DepartmentId,
                context.UserRoles.Any(ur => ur.UserId == u.Id && context.Roles.Any(r => r.Id == ur.RoleId && r.Name == RoleNames.Manager)),
                context.UserRoles.Any(ur => ur.UserId == u.Id && context.Roles.Any(r => r.Id == ur.RoleId && r.Name == RoleNames.HumanResources))))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ExpiringDocumentRow>> GetExpiringDocumentsAsync(
        Guid companyId, DateOnly until, CancellationToken cancellationToken = default)
    {
        // Şirket filtresi kapalı, şirket ELLE (soft delete filtresi çalışır)
        var reports = await context.EmployeeDocuments
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(d => d.CompanyId == companyId
                        && d.IsCurrent
                        && d.Type == DocumentType.HealthReport
                        && d.ExpiresOn != null
                        && d.ExpiresOn <= until
                        && (d.User.Status == AccountStatus.Active || d.User.Status == AccountStatus.PendingFirstLogin))
            .Select(d => new { d.User.FirstName, d.User.LastName, EndsOn = d.ExpiresOn!.Value })
            .ToListAsync(cancellationToken);

        var contracts = await context.EmployeeProfiles
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(p => p.CompanyId == companyId
                        && p.ContractType == ContractType.FixedTerm
                        && p.ContractEndDate != null
                        && p.ContractEndDate <= until
                        && (p.User.Status == AccountStatus.Active || p.User.Status == AccountStatus.PendingFirstLogin))
            .Select(p => new { p.User.FirstName, p.User.LastName, EndsOn = p.ContractEndDate!.Value })
            .ToListAsync(cancellationToken);

        return reports
            .Select(r => new ExpiringDocumentRow($"{r.FirstName} {r.LastName}", ExpiringDocumentKind.HealthReport, r.EndsOn))
            .Concat(contracts.Select(c => new ExpiringDocumentRow($"{c.FirstName} {c.LastName}", ExpiringDocumentKind.FixedTermContract, c.EndsOn)))
            .OrderBy(d => d.ExpiresOn)
            .ToList();
    }
}