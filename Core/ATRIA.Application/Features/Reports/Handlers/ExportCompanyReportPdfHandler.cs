using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.CompanySettings.Services;
using ATRIA.Application.Features.Reports.Helpers;
using ATRIA.Application.Features.Reports.Queries;
using ATRIA.Application.Features.Reports.Results;
using ATRIA.Application.Features.Reports.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.Reports.Handlers;

// Şirket raporunun PDF'i: ekrandaki şirket raporuyla AYNI hesap (CompanyReportBuilder), üstte logo, altta "Hazırlayan".
public class ExportCompanyReportPdfHandler(
    ICurrentUserService currentUser,
    IRepository<Company> companyRepository,
    CompanyReportAccess access,
    CompanyReportBuilder reportBuilder,
    ReportPreparer preparer,
        IAuditLog auditLog,
    CompanyLogoLoader logoLoader,
    ICompanyReportPdfRenderer pdfRenderer) : IRequestHandler<GetCompanyReportPdfQuery, BaseResult<ExportFileResult>>
{
    public async Task<BaseResult<ExportFileResult>> Handle(GetCompanyReportPdfQuery request, CancellationToken cancellationToken)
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

        CompanyReportAccessResult target = await access.ResolveAsync(company.Id, request.DepartmentId, cancellationToken);
        if (!target.IsAllowed)
        {
            return target.ToFailure<ExportFileResult>();
        }

        CompanyReportScope scope = target.Scope!;
        CompanyReportResult report = await reportBuilder.BuildAsync(company, scope, from, to, cancellationToken);
        string? departmentName = scope.AllowedDepartments.FirstOrDefault(d => d.Id == scope.SelectedDepartmentId)?.Name;

        byte[] content = pdfRenderer.Render(new CompanyReportDocument(
            company.Name,
            await logoLoader.LoadEmbeddableAsync(company, cancellationToken),
            AppTimeZone.ToTurkeyTime(DateTime.UtcNow),
            await preparer.GetPreparedByAsync(company.Id, cancellationToken),
            departmentName ?? "Tüm şirket",
            report));

        string fileName = ReportFileName.ForCompanyReport(departmentName, from, report.To, "pdf");


        // İşlem kaydı. Kayıt yazılamazsa dosya verilmez.
        await auditLog.AddAndSaveAsync(ReportAuditEntries.ForCompany(
            AuditEvents.CompanyReportPdfDownloaded, departmentName ?? "Tüm şirket", from, report.To), cancellationToken);

        return BaseResult<ExportFileResult>.Success(new ExportFileResult(content, fileName, FileContentTypes.Pdf));
    }
}