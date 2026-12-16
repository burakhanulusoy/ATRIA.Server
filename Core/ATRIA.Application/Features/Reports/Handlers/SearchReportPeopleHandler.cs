using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Reports.Queries;
using ATRIA.Application.Features.Reports.Results;
using ATRIA.Application.Features.Reports.Services;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Reports.Handlers;

// "Kişisel raporlar, kişi ara": sadece raporu açılabilecek kişiler (PersonReportAccess ile aynı kapsam).
// Müdür: herkes (kapatılmış hesaplar dahil). Departman yöneticisi: yönettiği departmandaki açık hesaplar.
public class SearchReportPeopleHandler(
    ICurrentUserService currentUser,
    IReportReadService reportReadService,
    PersonReportAccess access) : IRequestHandler<SearchReportPeopleQuery, BaseResult<List<ReportPersonOptionResult>>>
{
    private const int Limit = 50;

    public async Task<BaseResult<List<ReportPersonOptionResult>>> Handle(SearchReportPeopleQuery request, CancellationToken cancellationToken)
    {
        Guid companyId = currentUser.CompanyId!.Value;

        PersonReportScope? scope = await access.GetScopeAsync(companyId, cancellationToken);
        if (scope is null)
        {
            return BaseResult<List<ReportPersonOptionResult>>.Forbidden(PersonReportAccess.NotAllowedMessage);
        }

        IReadOnlyList<ReportPersonOptionRow> rows = await reportReadService.SearchReportPeopleAsync(
            companyId, scope.DepartmentIds, scope.IncludeClosed, request.Search, Limit, cancellationToken);

        List<ReportPersonOptionResult> result = rows
            .Select(r => new ReportPersonOptionResult
            {
                UserId = r.UserId,
                FullName = $"{r.FirstName} {r.LastName}",
                Title = r.Title,
                DepartmentName = r.DepartmentName,
                IsClosed = r.Status == AccountStatus.Closed
            })
            .ToList();

        return BaseResult<List<ReportPersonOptionResult>>.Success(result);
    }
}