using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Reports.Helpers;
using ATRIA.Application.Features.Reports.Queries;
using ATRIA.Application.Features.Reports.Results;
using ATRIA.Application.Features.Reports.Services;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.Reports.Handlers;

// Şirket raporu. Kim neyi görür: CompanyReportAccess (PDF ve Excel ile ortak).
// Toplantı kapasitesi kartı sadece müdürde.
public class GetCompanyReportHandler(
    ICurrentUserService currentUser,
    IRepository<Company> companyRepository,
    CompanyReportAccess access,
    CompanyReportBuilder reportBuilder) : IRequestHandler<GetCompanyReportQuery, BaseResult<CompanyReportResult>>
{
    public async Task<BaseResult<CompanyReportResult>> Handle(GetCompanyReportQuery request, CancellationToken cancellationToken)
    {
        ReportPeriodError? periodError = ReportPeriod.TryResolve(request.From, request.To, out DateOnly from, out DateOnly to);
        if (periodError is not null)
        {
            return BaseResult<CompanyReportResult>.Fail(periodError.PropertyName, periodError.Message, ErrorType.Validation);
        }

        Company? company = await companyRepository.GetByIdAsync(currentUser.CompanyId!.Value);
        if (company is null)
        {
            return BaseResult<CompanyReportResult>.NotFound("Şirket bulunamadı.");
        }

        CompanyReportAccessResult target = await access.ResolveAsync(company.Id, request.DepartmentId, cancellationToken);
        if (!target.IsAllowed)
        {
            return target.ToFailure<CompanyReportResult>();
        }

        CompanyReportResult result = await reportBuilder.BuildAsync(company, target.Scope!, from, to, cancellationToken);
        return BaseResult<CompanyReportResult>.Success(result);
    }
}