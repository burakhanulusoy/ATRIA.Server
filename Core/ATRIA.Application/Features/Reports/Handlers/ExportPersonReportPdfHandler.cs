using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.CompanySettings.Services;
using ATRIA.Application.Features.Reports.Helpers;
using ATRIA.Application.Features.Reports.Queries;
using ATRIA.Application.Features.Reports.Results;
using ATRIA.Application.Features.Reports.Services;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.Reports.Handlers;

// Yöneticinin kişi raporunun PDF'i: Raporum PDF'iyle aynı sayfa düzeni; başlık "Çalışma Raporu",
// altta "Hazırlayan: ad (rol), tarih saat". Yetki ve izin gizleme ekrandaki kişi raporuyla aynı.
public class ExportPersonReportPdfHandler(
    ICurrentUserService currentUser,
    IRepository<Company> companyRepository,
    IReportReadService reportReadService,
    PersonReportAccess access,
    PersonalReportBuilder reportBuilder,
    CompanyLogoLoader logoLoader,
    IPersonalReportPdfRenderer pdfRenderer) : IRequestHandler<GetPersonReportPdfQuery, BaseResult<ExportFileResult>>
{
    public async Task<BaseResult<ExportFileResult>> Handle(GetPersonReportPdfQuery request, CancellationToken cancellationToken)
    {
        ReportPeriodError? periodError = ReportPeriod.TryResolve(request.From, request.To, out DateOnly from, out DateOnly to);
        if (periodError is not null)
        {
            return BaseResult<ExportFileResult>.Fail(periodError.PropertyName, periodError.Message, ErrorType.Validation);
        }

        Company? company = await companyRepository.GetByIdAsync(currentUser.CompanyId!.Value);
        if (company is null)
        {
            return BaseResult<ExportFileResult>.NotFound("Şirket bulunamadı.");
        }

        PersonReportAccessResult target = await access.ResolveAsync(company.Id, request.UserId, cancellationToken);
        if (!target.IsAllowed)
        {
            return target.ToFailure<ExportFileResult>();
        }

        ReportPersonRow person = target.Person!;
        PersonalReportResult report = await reportBuilder.BuildAsync(company, request.UserId, from, to, cancellationToken);
        if (!target.IsSelf)
        {
            ReportPrivacy.HideLeaveTypes(report);
        }

        // Hazırlayan: PDF'i indiren kişi (kağıda dökülen kişisel veride kimin çıkardığı görünsün)
        ReportPersonRow? preparer = await reportReadService.GetReportPersonAsync(company.Id, currentUser.UserId!.Value, cancellationToken);
        string preparedBy = preparer is null
            ? access.GetCurrentRoleName()
            : $"{preparer.FirstName} {preparer.LastName} ({access.GetCurrentRoleName()})";

        byte[]? logo = await logoLoader.LoadEmbeddableAsync(company, cancellationToken);
        DateTime generatedAt = AppTimeZone.ToTurkeyTime(DateTime.UtcNow);

        byte[] content = pdfRenderer.Render(new PersonalReportDocument(
            company.Name,
            logo,
            generatedAt,
            $"{person.FirstName} {person.LastName}",
            person.Title,
            person.DepartmentName,
            report,
            ReportTitle: "Çalışma Raporu",
            PreparedBy: preparedBy));

        // "Rapor_Ahmet_Yilmaz_2026-12-01_2026-12-31.pdf"
        string fileName = $"Rapor_{ReportFileName.PersonPart(person.FirstName, person.LastName)}_{from:yyyy-MM-dd}_{to:yyyy-MM-dd}.pdf";

        return BaseResult<ExportFileResult>.Success(new ExportFileResult(content, fileName, FileContentTypes.Pdf));
    }
}