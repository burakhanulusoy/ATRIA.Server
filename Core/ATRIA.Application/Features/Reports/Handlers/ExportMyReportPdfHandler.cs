using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.CompanySettings.Services;
using ATRIA.Application.Features.People.Helpers;
using ATRIA.Application.Features.Reports.Helpers;
using ATRIA.Application.Features.Reports.Queries;
using ATRIA.Application.Features.Reports.Results;
using ATRIA.Application.Features.Reports.Services;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.Reports.Handlers;

// Raporum PDF'i: ekrandaki Raporum ile AYNI hesap (PersonalReportBuilder), üstte şirket logosu.
public class ExportMyReportPdfHandler(
    ICurrentUserService currentUser,
    IRepository<Company> companyRepository,
    IReportReadService reportReadService,
    PersonalReportBuilder reportBuilder,
    CompanyLogoLoader logoLoader,
    IPersonalReportPdfRenderer pdfRenderer) : IRequestHandler<GetMyReportPdfQuery, BaseResult<ExportFileResult>>
{
    public async Task<BaseResult<ExportFileResult>> Handle(GetMyReportPdfQuery request, CancellationToken cancellationToken)
    {
        ReportPeriodError? periodError = ReportPeriod.TryResolve(request.From, request.To, out DateOnly from, out DateOnly to);
        if (periodError is not null)
        {
            return BaseResult<ExportFileResult>.Fail(periodError.PropertyName, periodError.Message, ErrorType.Validation);
        }

        Guid userId = currentUser.UserId!.Value;
        Company? company = await companyRepository.GetByIdAsync(currentUser.CompanyId!.Value);
        if (company is null)
        {
            return BaseResult<ExportFileResult>.NotFound("Şirket bulunamadı.");
        }

        ReportPersonRow? person = await reportReadService.GetReportPersonAsync(company.Id, userId, cancellationToken);
        if (person is null)
        {
            return BaseResult<ExportFileResult>.NotFound("Kişi bulunamadı.");
        }

        PersonalReportResult report = await reportBuilder.BuildAsync(company, userId, from, to, cancellationToken);
        byte[]? logo = await logoLoader.LoadEmbeddableAsync(company, cancellationToken);
        DateTime generatedAt = AppTimeZone.ToTurkeyTime(DateTime.UtcNow);

        byte[] content = pdfRenderer.Render(new PersonalReportDocument(
            company.Name,
            logo,
            generatedAt,
            $"{person.FirstName} {person.LastName}",
            person.Title,
            person.DepartmentName,
            report));

        // Dosya adında Türkçe karakter yok (her sistemde sorunsuz): "Raporum_Ahmet_Yilmaz_2026-12-01_2026-12-31.pdf"
        string fileName = $"Raporum_{FileNamePart(person.FirstName, person.LastName)}_{from:yyyy-MM-dd}_{to:yyyy-MM-dd}.pdf";

        return BaseResult<ExportFileResult>.Success(new ExportFileResult(content, fileName, FileContentTypes.Pdf));
    }

    // "Ahmet Yılmaz" -> "Ahmet_Yilmaz" (kullanıcı adı kuralıyla sadeleştirip her parçanın baş harfi büyük)
    private static string FileNamePart(string firstName, string lastName)
    {
        IEnumerable<string> parts = LoginNameGenerator.CreateBase(firstName, lastName)
            .Split('.', StringSplitOptions.RemoveEmptyEntries)
            .Select(part => char.ToUpperInvariant(part[0]) + part[1..]);

        return string.Join('_', parts);
    }
}