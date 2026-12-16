using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Reports.Queries;
using ATRIA.Application.Features.Reports.Results;
using ATRIA.Application.Features.Reports.Services;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.Reports.Handlers;

// Raporum. Hesap PersonalReportBuilder'da (4. adımda yöneticinin kişi raporu da aynısını kullanır).
public class GetMyReportHandler(
    ICurrentUserService currentUser,
    IRepository<Company> companyRepository,
    PersonalReportBuilder reportBuilder) : IRequestHandler<GetMyReportQuery, BaseResult<PersonalReportResult>>
{
    public async Task<BaseResult<PersonalReportResult>> Handle(GetMyReportQuery request, CancellationToken cancellationToken)
    {
        Company? company = await companyRepository.GetByIdAsync(currentUser.CompanyId!.Value);
        if (company is null)
        {
            return BaseResult<PersonalReportResult>.NotFound("Şirket bulunamadı.");
        }

        // Boş tarihler: bitiş bugün, başlangıç bitişin ayının 1'i (bu ay)
        DateOnly to = request.To ?? AppTimeZone.TodayInTurkey();
        DateOnly from = request.From ?? new DateOnly(to.Year, to.Month, 1);

        // Biri boş gelince doğrulayıcı göremez: varsayılanlardan sonra tekrar
        if (to < from)
        {
            return BaseResult<PersonalReportResult>.Fail("To", "Dönemin bitişi başlangıcından önce olamaz.", ErrorType.Validation);
        }
        if (to >= from.AddMonths(12))
        {
            return BaseResult<PersonalReportResult>.Fail("To", "Rapor dönemi en fazla 12 ay olabilir.", ErrorType.Validation);
        }

        PersonalReportResult result = await reportBuilder.BuildAsync(company, currentUser.UserId!.Value, from, to, cancellationToken);
        return BaseResult<PersonalReportResult>.Success(result);
    }
}