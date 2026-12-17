using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.CompanySettings.Services;
using ATRIA.Application.Features.Reports.Helpers;
using ATRIA.Application.Features.Reports.Queries;
using ATRIA.Application.Features.Reports.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.Reports.Handlers;

// Şirket raporunun kişi bazında Excel'i: "Kişiler" ve "Günlük döküm". Rakamlar ekrandakiyle AYNI hesap.
public class ExportCompanyReportExcelHandler(
    ICurrentUserService currentUser,
    IRepository<Company> companyRepository,
    CompanyReportAccess access,
        IAuditLog auditLog,
    CompanyReportBuilder reportBuilder,
    ReportPreparer preparer,
    CompanyLogoLoader logoLoader,
    ICompanyReportExcelExporter excelExporter) : IRequestHandler<GetCompanyReportExcelQuery, BaseResult<ExportFileResult>>
{
    public async Task<BaseResult<ExportFileResult>> Handle(GetCompanyReportExcelQuery request, CancellationToken cancellationToken)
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
        CompanyReportExportRows rows = await reportBuilder.BuildExportRowsAsync(company, scope, from, to, cancellationToken);
        string? departmentName = scope.AllowedDepartments.FirstOrDefault(d => d.Id == scope.SelectedDepartmentId)?.Name;

        // Rakamlar bugüne kadar (dönem bugünden sonrasını kapsıyorsa bitiş bugün)
        DateOnly today = AppTimeZone.TodayInTurkey();
        DateOnly shownTo = to > today ? today : to;

        byte[] content = excelExporter.Export(new CompanyReportExcelDocument(
            company.Name,
            await logoLoader.LoadEmbeddableAsync(company, cancellationToken),
            AppTimeZone.ToTurkeyTime(DateTime.UtcNow),
            await preparer.GetPreparedByAsync(company.Id, cancellationToken),
            departmentName ?? "Tüm şirket",
            from,
            shownTo,
            rows.People,
            rows.Days));

        string fileName = ReportFileName.ForCompanyReport(departmentName, from, shownTo, "xlsx");


        // İşlem kaydı. Kayıt yazılamazsa dosya verilmez.
        await auditLog.AddAndSaveAsync(ReportAuditEntries.ForCompany(
            AuditEvents.CompanyReportExcelDownloaded, departmentName ?? "Tüm şirket", from, shownTo), cancellationToken);

        return BaseResult<ExportFileResult>.Success(new ExportFileResult(content, fileName, FileContentTypes.Excel));
    }
}