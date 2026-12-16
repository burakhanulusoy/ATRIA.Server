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

// Raporum. Hesap PersonalReportBuilder'da (4. adımda yöneticinin kişi raporu da aynısını kullanır).
// Dönem kuralları ReportPeriod'da (PDF ile ortak).
public class GetMyReportHandler(
    ICurrentUserService currentUser,
    IRepository<Company> companyRepository,
    PersonalReportBuilder reportBuilder) : IRequestHandler<GetMyReportQuery, BaseResult<PersonalReportResult>>
{
    public async Task<BaseResult<PersonalReportResult>> Handle(GetMyReportQuery request, CancellationToken cancellationToken)
    {
        ReportPeriodError? periodError = ReportPeriod.TryResolve(request.From, request.To, out DateOnly from, out DateOnly to);
        if (periodError is not null)
        {
            return BaseResult<PersonalReportResult>.Fail(periodError.PropertyName, periodError.Message, ErrorType.Validation);
        }

        Company? company = await companyRepository.GetByIdAsync(currentUser.CompanyId!.Value);
        if (company is null)
        {
            return BaseResult<PersonalReportResult>.NotFound("Şirket bulunamadı.");
        }

        PersonalReportResult result = await reportBuilder.BuildAsync(company, currentUser.UserId!.Value, from, to, cancellationToken);
        return BaseResult<PersonalReportResult>.Success(result);
    }
}