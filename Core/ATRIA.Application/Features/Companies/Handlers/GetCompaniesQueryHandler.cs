using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Companies.Helpers;
using ATRIA.Application.Features.Companies.Queries;
using ATRIA.Application.Features.Companies.Results;
using ATRIA.Domain.Enums;
using MediatR;
using System.Globalization;

namespace ATRIA.Application.Features.Companies.Handlers;

// Şirketler listesi ve üstteki kartlar. Bütün şirketler TEK sorguyla gelir, rozet, süzgeç, arama ve sayfa bellekte:
// rozet ve süzgeç aynı hesaptan çıksın (CompanyStateCalculator). Şirket sayısı binleri aşarsa süzgeç SQL'e taşınır.
public class GetCompaniesQueryHandler(ICompanyAdminStore companyAdminStore)
    : IRequestHandler<GetCompaniesQuery, BaseResult<CompanyListResult>>
{
    private const int PageSize = 20;
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public async Task<BaseResult<CompanyListResult>> Handle(GetCompaniesQuery request, CancellationToken cancellationToken)
    {
        IReadOnlyList<CompanyAdminRow> rows = await companyAdminStore.GetCompanyRowsAsync(cancellationToken);

        DateOnly today = AppTimeZone.TodayInTurkey();
        DateTime nowUtc = DateTime.UtcNow;

        List<CompanyListItemResult> items = rows.Select(row => ToItem(row, today, nowUtc)).ToList();

        // Kartlar süzgeçten bağımsız: bütün şirketler
        var summary = new CompanyListSummary
        {
            CompanyCount = rows.Count,
            ActiveCount = rows.Count(r => r.Status == CompanyStatus.Active && r.Plan != SubscriptionPlan.Trial),
            TrialCount = rows.Count(r => r.Status == CompanyStatus.Active && r.Plan == SubscriptionPlan.Trial),
            SetupCount = rows.Count(r => r.Status == CompanyStatus.Setup),
            SuspendedCount = rows.Count(r => r.Status == CompanyStatus.Suspended),
            UserCount = rows.Sum(r => r.SeatCount),
            AttentionCount = items.Count(i => i.NeedsAttention)
        };

        IEnumerable<CompanyListItemResult> filtered = items;

        CompanyListFilter filter = request.Status ?? CompanyListFilter.All;
        if (filter != CompanyListFilter.All)
        {
            filtered = filtered.Where(i => CompanyStateCalculator.Matches(i.DisplayStatus, filter));
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            string search = CompanyStateCalculator.NormalizeSearch(request.Search);
            filtered = filtered.Where(i =>
                CompanyStateCalculator.ContainsTurkish(i.Name, search)
                || CompanyStateCalculator.ContainsTurkish(i.Code, search)
                || CompanyStateCalculator.ContainsTurkish(i.ManagerName, search));
        }

        // Türkçe alfabe sırası ("Çağrı" C'den sonra, Ç'de)
        List<CompanyListItemResult> matched = filtered
            .OrderBy(i => i.Name, StringComparer.Create(Turkish, ignoreCase: true))
            .ToList();

        int page = Math.Max(request.Page ?? 1, 1);

        var result = new CompanyListResult
        {
            Summary = summary,
            Companies = new PagedResult<CompanyListItemResult>
            {
                Items = matched.Skip((page - 1) * PageSize).Take(PageSize).ToList(),
                TotalCount = matched.Count,
                Page = page,
                PageSize = PageSize
            }
        };

        return BaseResult<CompanyListResult>.Success(result);
    }

    private static CompanyListItemResult ToItem(CompanyAdminRow row, DateOnly today, DateTime nowUtc)
    {
        CompanyState state = CompanyStateCalculator.Describe(row.Status, row.Plan, row.SubscriptionEndDate, today);

        return new CompanyListItemResult
        {
            Id = row.Id,
            Name = row.Name,
            Code = row.Code,
            Sector = row.Sector,
            ManagerName = row.ManagerName,
            SeatCount = row.SeatCount,
            UserLimit = row.UserLimit,
            Plan = row.Plan,
            PlanText = DisplayNames.ForSubscriptionPlan(row.Plan),
            DisplayStatus = state.Status,
            StatusText = CompanyStateCalculator.StatusText(state, row.ManagerSecured),
            ManagerSecured = row.ManagerSecured,
            SubscriptionEndDate = row.SubscriptionEndDate,
            DaysLeft = state.DaysLeft,
            NeedsAttention = row.ManagerSecured || CompanyStateCalculator.NeedsAttention(state, row.CreatedAt, row.SeatCount, row.UserLimit, nowUtc)
        };
    }
}