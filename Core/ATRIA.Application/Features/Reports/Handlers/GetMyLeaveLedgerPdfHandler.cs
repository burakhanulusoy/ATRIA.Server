using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Reports.Helpers;
using ATRIA.Application.Features.Reports.Queries;
using ATRIA.Application.Features.Reports.Services;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.Reports.Handlers;

// Yıllık izin defteri. Kim neyi alır (16 Aralık 2026):
// - Herkes kendi defterini (PDF).
// - İK ve müdür: herkesin defteri (tek kişi ya da toplu PDF, Excel); kapatılmış hesaplar dahil ("Ayrıldı"), taslaklar hariç.
// - Departman yöneticisi ekibininkini göremez (defter bir İK belgesi).
// Yıl: kişinin Atria'ya eklendiği yıldan bu yıla (devir zinciri o yıldan başlar).
public class GetMyLeaveLedgerPdfHandler(
    ICurrentUserService currentUser,
    IRepository<Company> companyRepository,
    IReportReadService reportReadService,
    LeaveLedgerBuilder ledgerBuilder,
    ILeaveLedgerPdfRenderer pdfRenderer) : IRequestHandler<GetMyLeaveLedgerPdfQuery, BaseResult<ExportFileResult>>
{
    public async Task<BaseResult<ExportFileResult>> Handle(GetMyLeaveLedgerPdfQuery request, CancellationToken cancellationToken)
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

        IReadOnlyList<LedgerPersonRow> people = await reportReadService.GetLedgerPeopleAsync(
            company.Id, [currentUser.UserId!.Value], null, cancellationToken);
        LedgerPersonRow? person = people.FirstOrDefault();
        if (person is null)
        {
            return BaseResult<ExportFileResult>.NotFound("Kişi bulunamadı.");
        }

        if (!LedgerYear.HasLedger(person.CreatedAt, year))
        {
            return BaseResult<ExportFileResult>.Fail("Year", "Bu yıl için izin defteri yok: Atria'ya daha sonra eklendiniz.", ErrorType.Validation);
        }

        LeaveLedgerDocument document = await ledgerBuilder.BuildAsync(company, people, year, person.FullName, cancellationToken);
        string fileName = ReportFileName.ForLeaveLedger(year, ReportFileName.PersonPart(person.FirstName, person.LastName), "pdf");

        return BaseResult<ExportFileResult>.Success(new ExportFileResult(pdfRenderer.Render(document), fileName, FileContentTypes.Pdf));
    }
}