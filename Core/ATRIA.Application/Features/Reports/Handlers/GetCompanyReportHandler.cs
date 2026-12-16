using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Reports.Helpers;
using ATRIA.Application.Features.Reports.Queries;
using ATRIA.Application.Features.Reports.Results;
using ATRIA.Application.Features.Reports.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.Reports.Handlers;

// Şirket raporu. Kim neyi görür (16 Aralık 2026 kararı):
// - Müdür: bütün şirket; departman süzgeci serbest. Toplantı kapasitesi kartı sadece müdürde.
// - Departman yöneticisi: sadece yönettiği departman (süzgeç kilitli; kartlar, "Şu an ofiste", bekleyen izinler de).
// - İK ve çalışan: 403.
public class GetCompanyReportHandler(
    ICurrentUserService currentUser,
    IRepository<Company> companyRepository,
    IReportReadService reportReadService,
    CompanyReportBuilder reportBuilder) : IRequestHandler<GetCompanyReportQuery, BaseResult<CompanyReportResult>>
{
    public async Task<BaseResult<CompanyReportResult>> Handle(GetCompanyReportQuery request, CancellationToken cancellationToken)
    {
        bool isCompanyManager = currentUser.IsInRole(RoleNames.Manager);
        if (!isCompanyManager && !currentUser.IsInRole(RoleNames.DepartmentManager))
        {
            return BaseResult<CompanyReportResult>.Forbidden("Şirket raporunu sadece müdür ve departman yöneticileri görebilir.");
        }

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

        // Görebildiği departmanlar: müdür hepsi, departman yöneticisi yönettikleri
        IReadOnlyList<ReportDepartmentRow> departments = await reportReadService.GetReportDepartmentsAsync(company.Id, cancellationToken);
        List<ReportDepartmentRow> allowed = isCompanyManager
            ? departments.ToList()
            : departments.Where(d => d.ManagerId == currentUser.UserId).ToList();

        if (!isCompanyManager && allowed.Count == 0)
        {
            return BaseResult<CompanyReportResult>.Forbidden("Yönettiğiniz bir departman yok.");
        }

        CompanyReportScope scope;
        if (request.DepartmentId is Guid departmentId)
        {
            if (allowed.All(d => d.Id != departmentId))
            {
                return isCompanyManager
                    ? BaseResult<CompanyReportResult>.NotFound("Departman bulunamadı.")
                    : BaseResult<CompanyReportResult>.Forbidden("Sadece yönettiğiniz departmanın raporunu görebilirsiniz.");
            }

            scope = new CompanyReportScope([departmentId], departmentId, allowed, isCompanyManager);
        }
        else if (isCompanyManager)
        {
            scope = new CompanyReportScope(null, null, allowed, true);
        }
        else
        {
            // Departman yöneticisi: yönettiği departman(lar)a kilitli
            Guid? selected = allowed.Count == 1 ? allowed[0].Id : null;
            scope = new CompanyReportScope(allowed.Select(d => d.Id).ToList(), selected, allowed, false);
        }

        CompanyReportResult result = await reportBuilder.BuildAsync(company, scope, from, to, cancellationToken);
        return BaseResult<CompanyReportResult>.Success(result);
    }
}