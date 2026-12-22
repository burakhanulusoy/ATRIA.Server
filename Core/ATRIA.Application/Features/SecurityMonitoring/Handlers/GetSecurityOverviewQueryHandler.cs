using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.SecurityMonitoring.Helpers;
using ATRIA.Application.Features.SecurityMonitoring.Queries;
using ATRIA.Application.Features.SecurityMonitoring.Results;
using ATRIA.Application.Features.SecurityMonitoring.Services;
using ATRIA.Domain.Constants;
using MediatR;

namespace ATRIA.Application.Features.SecurityMonitoring.Handlers;

// Güvenlik sayfası: sayılar veritabanında toplanır, burada sadece birleştirilir. Yetki uçta (Policies.AppOwner).
public class GetSecurityOverviewQueryHandler(
    ISecurityMonitoringStore store,
    SecurityAttentionBuilder attentionBuilder) : IRequestHandler<GetSecurityOverviewQuery, BaseResult<SecurityOverviewResult>>
{
    // Adresin kırılımında başarılı giriş de okunur ("Sonra giriş yapıldı"); sayılara girmez
    private static readonly IReadOnlyList<string> IpActivityCodes = [.. SecurityRules.EventCodes, AuditEvents.LoginSucceeded.Code];

    public async Task<BaseResult<SecurityOverviewResult>> Handle(GetSecurityOverviewQuery request, CancellationToken cancellationToken)
    {
        SecurityPeriod period = SecurityPeriod.Resolve(request.Period, DateTime.UtcNow);

        IReadOnlyDictionary<Guid, string> companyNames = await store.GetCompanyNamesAsync(cancellationToken);
        IReadOnlyList<SecurityHourlyRow> hourlyRows = await store.GetHourlyCountsAsync(
            SecurityRules.EventCodes, period.FromUtc, period.ToUtc, cancellationToken);
        IReadOnlyDictionary<string, int> previousTotals = await store.GetTotalsAsync(
            SecurityRules.EventCodes, period.PreviousFromUtc, period.PreviousToUtc, cancellationToken);
        IReadOnlyList<SecurityCriticalRow> criticalRows = await store.GetCriticalRowsAsync(
            SecurityRules.CriticalCodes, period.FromUtc, period.ToUtc, SecurityRules.MaxCriticalRows, cancellationToken);

        List<SecurityAttack> attacks = SecurityAttackGrouper.Group(criticalRows);

        var result = new SecurityOverviewResult
        {
            Period = period.Code,
            From = period.FromUtc,
            To = period.ToUtc,
            BucketHours = period.BucketHours,
            BucketStarts = period.BucketStarts,
            Events = SecurityEventCalculator.Build(period, hourlyRows, previousTotals, companyNames),
            MoreAttentionCount = Math.Max(attacks.Count - SecurityRules.MaxAttentions, 0),
            TopIps = await BuildTopIpsAsync(period, cancellationToken)
        };

        foreach (SecurityAttack attack in attacks.Take(SecurityRules.MaxAttentions))
        {
            result.Attentions.Add(await attentionBuilder.BuildAsync(attack, companyNames, cancellationToken));
        }

        return BaseResult<SecurityOverviewResult>.Success(result);
    }

    private async Task<List<SecurityIpResult>> BuildTopIpsAsync(SecurityPeriod period, CancellationToken cancellationToken)
    {
        IReadOnlyList<SecurityIpRow> rows = await store.GetTopIpsAsync(
            SecurityRules.EventCodes, period.FromUtc, period.ToUtc, SecurityRules.MaxIps, cancellationToken);

        // En fazla 5 küçük sorgu, (IpAddress, OccurredAt) indeksiyle
        var results = new List<SecurityIpResult>(rows.Count);
        foreach (SecurityIpRow row in rows)
        {
            IReadOnlyList<SecurityIpActivityRow> activity = await store.GetIpActivityAsync(
                IpActivityCodes, row.IpAddress, period.FromUtc, period.ToUtc, cancellationToken);

            results.Add(ToIpResult(row, activity));
        }

        return results;
    }

    private static SecurityIpResult ToIpResult(SecurityIpRow row, IReadOnlyList<SecurityIpActivityRow> activity)
    {
        List<SecurityIpActivityRow> failures = activity.Where(a => a.EventCode == AuditEvents.LoginFailed.Code).ToList();
        List<SecurityIpActivityRow> logins = activity.Where(a => a.EventCode == AuditEvents.LoginSucceeded.Code).ToList();

        bool loggedInAfter = failures.Count > 0 && logins.Count > 0
            && logins.Max(a => a.LastAt) > failures.Max(a => a.LastAt);

        SecurityIpStatus status = GetStatus(row, loggedInAfter);

        return new SecurityIpResult
        {
            IpAddress = IpAddressDisplay.Format(row.IpAddress),
            TotalCount = row.TotalCount,
            FailedLoginCount = row.FailedLoginCount,
            AccountCount = failures.Where(a => a.TargetId is not null).Select(a => a.TargetId).Distinct().Count(),
            CompanyCount = activity
                .Where(a => a.EventCode != AuditEvents.LoginSucceeded.Code && a.CompanyId is not null)
                .Select(a => a.CompanyId)
                .Distinct()
                .Count(),
            LastEventAt = row.LastEventAt,
            Status = status,
            StatusText = DescribeStatus(status),
            LoggedInAfter = loggedInAfter
        };
    }

    private static SecurityIpStatus GetStatus(SecurityIpRow row, bool loggedInAfter)
    {
        if (row.RateLimitedCount > 0)
        {
            return SecurityIpStatus.RateLimited;
        }

        if (row.AccountLockedCount > 0)
        {
            return SecurityIpStatus.AccountLocked;
        }

        if (row.BotCheckFailedCount > 0)
        {
            return SecurityIpStatus.BotCheckFailed;
        }

        return loggedInAfter ? SecurityIpStatus.LoggedInAfter : SecurityIpStatus.BelowLimit;
    }

    private static string DescribeStatus(SecurityIpStatus status)
    {
        return status switch
        {
            SecurityIpStatus.RateLimited => "İstek sınırı durdurdu",
            SecurityIpStatus.AccountLocked => "Hesap kilitlendi",
            SecurityIpStatus.BotCheckFailed => "Bot doğrulamasını geçemedi",
            SecurityIpStatus.LoggedInAfter => "Sonra giriş yapıldı",
            _ => "Sınırın altında"
        };
    }
}