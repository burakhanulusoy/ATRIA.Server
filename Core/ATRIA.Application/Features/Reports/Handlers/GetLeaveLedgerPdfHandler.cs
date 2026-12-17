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

// Yıllık izin defteri (İK ve müdür): tek kişi ya da toplu PDF. Kapsam ve yetki LeaveLedgerScope'ta.
public class GetLeaveLedgerPdfHandler(
    ICurrentUserService currentUser,
    IRepository<Company> companyRepository,
    LeaveLedgerScope scope,
        IAuditLog auditLog,
    LeaveLedgerBuilder ledgerBuilder,
    ILeaveLedgerPdfRenderer pdfRenderer) : IRequestHandler<GetLeaveLedgerPdfQuery, BaseResult<ExportFileResult>>
{
    public async Task<BaseResult<ExportFileResult>> Handle(GetLeaveLedgerPdfQuery request, CancellationToken cancellationToken)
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

        LeaveLedgerScopeResult target = await scope.ResolveAsync(company.Id, request.UserId, request.DepartmentId, year, cancellationToken);
        if (!target.IsAllowed)
        {
            return target.ToFailure<ExportFileResult>();
        }

        LeaveLedgerDocument document = await ledgerBuilder.BuildAsync(company, target.People, year, target.ScopeName, cancellationToken);
        string fileName = ReportFileName.ForLeaveLedger(year, target.FileNamePart, "pdf");



        // İşlem kaydı (kendi defteri hariç). Kayıt yazılamazsa dosya verilmez.
        if (request.UserId != currentUser.UserId)
        {
            await auditLog.AddAndSaveAsync(
                ReportAuditEntries.ForLeaveLedger(target.People, target.ScopeName, request.UserId is not null, year, "PDF"), cancellationToken);
        }

        return BaseResult<ExportFileResult>.Success(new ExportFileResult(pdfRenderer.Render(document), fileName, FileContentTypes.Pdf));
    }
}