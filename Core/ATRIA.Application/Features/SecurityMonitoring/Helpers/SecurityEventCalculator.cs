using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.SecurityMonitoring.Results;

namespace ATRIA.Application.Features.SecurityMonitoring.Helpers;

// 6 kartın, grafiğin ve "Şirketlere göre" listesinin hesabı. Veritabanına dokunmaz (saf hesap).
public static class SecurityEventCalculator
{
    public const string RemovedCompanyName = "Silinmiş şirket";

    public static List<SecurityEventResult> Build(
        SecurityPeriod period,
        IReadOnlyList<SecurityHourlyRow> rows,
        IReadOnlyDictionary<string, int> previousTotals,
        IReadOnlyDictionary<Guid, string> companyNames)
    {
        ILookup<string, SecurityHourlyRow> rowsByCode = rows.ToLookup(r => r.EventCode);

        return SecurityRules.Events
            .Select(info => BuildEvent(info, period, rowsByCode[info.Code].ToList(), previousTotals.GetValueOrDefault(info.Code), companyNames))
            .ToList();
    }

    private static SecurityEventResult BuildEvent(
        SecurityEventInfo info,
        SecurityPeriod period,
        List<SecurityHourlyRow> rows,
        int previousCount,
        IReadOnlyDictionary<Guid, string> companyNames)
    {
        var counts = new int[period.BucketStarts.Count];
        foreach (SecurityHourlyRow row in rows)
        {
            counts[period.BucketIndex(row.Hour)] += row.Count;
        }

        List<SecurityCompanyCountResult> companies = rows
            .Where(r => r.CompanyId is not null)
            .GroupBy(r => r.CompanyId!.Value)
            .Select(g => new SecurityCompanyCountResult(
                g.Key,
                companyNames.GetValueOrDefault(g.Key, RemovedCompanyName),
                g.Sum(r => r.Count)))
            .OrderByDescending(c => c.Count)
            .ThenBy(c => c.Name, StringComparer.CurrentCulture)
            .ToList();

        int total = rows.Sum(r => r.Count);

        return new SecurityEventResult
        {
            Type = info.Type,
            Name = info.Name,
            Count = total,
            PreviousCount = previousCount,
            ChangePercent = ChangePercent(total, previousCount),
            Counts = counts.ToList(),
            Companies = companies.Take(SecurityRules.MaxCompanies).ToList(),
            OtherCompanyCount = Math.Max(companies.Count - SecurityRules.MaxCompanies, 0),
            OtherCompaniesTotal = companies.Skip(SecurityRules.MaxCompanies).Sum(c => c.Count),
            WithoutCompanyCount = rows.Where(r => r.CompanyId is null).Sum(r => r.Count)
        };
    }

    // Önceki dönemde hiç yoksa yüzde anlamsız: null
    private static int? ChangePercent(int current, int previous)
    {
        if (previous == 0)
        {
            return null;
        }

        return (int)Math.Round((current - previous) * 100.0 / previous, MidpointRounding.AwayFromZero);
    }
}