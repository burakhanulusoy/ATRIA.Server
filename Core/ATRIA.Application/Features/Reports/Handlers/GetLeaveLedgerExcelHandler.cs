using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Reports.Helpers;
using ATRIA.Application.Features.Reports.Queries;
using ATRIA.Application.Features.Reports.Services;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.Reports.Handlers;

// Yıllık izin defterinin Excel'i (İK ve müdür): "Özet" ve "İzin kayıtları". Kapsam ve yetki LeaveLedgerScope'ta.
public class GetLeaveLedgerExcelHandler(
    ICurrentUserService currentUser,
    IRepository<Company> companyRepository,
    LeaveLedgerScope scope,
        IAuditLog auditLog,
    LeaveLedgerBuilder ledgerBuilder,
    ILeaveLedgerExcelExporter excelExporter) : IRequestHandler<GetLeaveLedgerExcelQuery, BaseResult<ExportFileResult>>
{
    public async Task<BaseResult<ExportFileResult>> Handle(GetLeaveLedgerExcelQuery request, CancellationToken cancellationToken)
    {
        string? yearError = LedgerYear.TryResolve(request.Year, out int year);
        if (yearError is not null)
        {
            return BaseResult<ExportFileResult>.Fail("Year", yearError, ErrorType.Validation);
        }

        Company? company = await companyRepository.GetByIdAsync(currentUser.CompanyId!.Value);
        if (company is null)
        {
            return BaseResult<ExportFileResult>.NotFound("Şirket bulunamadı.");
        }

        LeaveLedgerScopeResult target = await scope.ResolveAsync(company.Id, null, request.DepartmentId, year, cancellationToken);
        if (!target.IsAllowed)
        {
            return target.ToFailure<ExportFileResult>();
        }

        LeaveLedgerDocument document = await ledgerBuilder.BuildAsync(company, target.People, year, target.ScopeName, cancellationToken);
        string fileName = ReportFileName.ForLeaveLedger(year, target.FileNamePart, "xlsx");


        // İşlem kaydı (Excel her zaman toplu: departman ya da bütün şirket). Kayıt yazılamazsa dosya verilmez.
        await auditLog.AddAndSaveAsync(
            ReportAuditEntries.ForLeaveLedger(target.People, target.ScopeName, false, year, "Excel"), cancellationToken);

        return BaseResult<ExportFileResult>.Success(new ExportFileResult(excelExporter.Export(document), fileName, FileContentTypes.Excel));
    }
}