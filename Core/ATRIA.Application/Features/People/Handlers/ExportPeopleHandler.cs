using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.CompanySettings.Services;
using ATRIA.Application.Features.People.Queries;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.People.Handlers;

public class ExportPeopleHandler(
    IUserReadService userReadService,
    IRepository<Company> companyRepository,
    IRepository<Department> departmentRepository,
    IPeopleExcelExporter excelExporter,
    CompanyLogoLoader logoLoader,
        IAuditLog auditLog,
    ICurrentUserService currentUser) : IRequestHandler<ExportPeopleQuery, BaseResult<ExportFileResult>>
{
    public async Task<BaseResult<ExportFileResult>> Handle(ExportPeopleQuery request, CancellationToken cancellationToken)
    {
        Guid? companyId = currentUser.CompanyId;
        if (companyId is null)
        {
            return BaseResult<ExportFileResult>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        Company? company = await companyRepository.GetByIdAsync(companyId.Value);
        if (company is null)
        {
            return BaseResult<ExportFileResult>.NotFound("Şirket bulunamadı.");
        }

        // Liste ekranıyla AYNI filtre

        var filter = new PeopleListFilter(request.Search, request.DepartmentId, request.Role, request.Status, request.Secured);


        IReadOnlyList<PersonExportRow> rows = await userReadService.GetPeopleForExportAsync(companyId.Value, filter, cancellationToken);

        string filterDescription = await DescribeFilterAsync(request);
        DateTime generatedAt = AppTimeZone.ToTurkeyTime(DateTime.UtcNow);
        byte[]? logo = await logoLoader.LoadEmbeddableAsync(company, cancellationToken);

        byte[] content = excelExporter.Export(new PeopleExcelReport(company.Name, filterDescription, generatedAt, rows, logo));

        // Dosya adında Türkçe karakter yok: her işletim sisteminde ve e-posta ekinde sorunsuz
        string fileName = $"Kisiler_{company.Code}_{generatedAt:yyyy-MM-dd}.xlsx";


        // İşlem kaydı (kişisel veri listesi, KVKK): süzgeç ve kişi sayısı. Kayıt yazılamazsa dosya verilmez.
        await auditLog.AddAndSaveAsync(new AuditEntry
        {
            Event = AuditEvents.PeopleListExported,
            TargetType = AuditTargetType.Report,
            TargetName = "Kişiler listesi",
            Summary = filterDescription,
            Details =
            [
                new AuditLogDetail { Label = "Süzgeç", Value = filterDescription },
                new AuditLogDetail { Label = "Kişi sayısı", Value = rows.Count.ToString() }
            ]
        }, cancellationToken);

        return BaseResult<ExportFileResult>.Success(new ExportFileResult(content, fileName, FileContentTypes.Excel));
    }

    // Dosyanın 2. satırı: "Filtre: Departman: Yazılım · Rol: Çalışan · Hesap: Aktif"
    // Dosya başkasına gönderildiğinde listenin TAMAMI mı, bir kısmı mı olduğu anlaşılsın.
    private async Task<string> DescribeFilterAsync(ExportPeopleQuery request)
    {
        var parts = new List<string>();

        if (request.DepartmentId is not null)
        {
            Department? department = await departmentRepository.GetByIdAsync(request.DepartmentId.Value);
            parts.Add($"Departman: {department?.Name ?? "-"}");
        }

        if (!string.IsNullOrEmpty(request.Role))
        {
            parts.Add($"Rol: {DisplayNames.ForRole(request.Role)}");
        }

        if (request.Status is not null)
        {
            parts.Add($"Hesap: {DisplayNames.ForAccountStatus(request.Status.Value)}");
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            parts.Add($"Arama: \"{request.Search.Trim()}\"");
        }

        if (parts.Count == 0)
        {
            return "Filtre yok (taslaklar hariç bütün kişiler)";
        }

        return "Filtre: " + string.Join(" · ", parts);
    }
}