using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.People.Queries;
using ATRIA.Domain.Entities;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.People.Handlers;

public class ExportPeopleHandler(
    IUserReadService userReadService,
    IRepository<Company> companyRepository,
    IRepository<Department> departmentRepository,
    IPeopleExcelExporter excelExporter,
    IImageStorage imageStorage,
    ICurrentUserService currentUser,
    ILogger<ExportPeopleHandler> logger) : IRequestHandler<ExportPeopleQuery, BaseResult<ExportFileResult>>
{
    private const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    // Excel'in gömebildiği resim türleri (SVG desteklenmez)
    private static readonly string[] EmbeddableImageTypes = ["image/png", "image/jpeg"];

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
        var filter = new PeopleListFilter(request.Search, request.DepartmentId, request.Role, request.Status);
        IReadOnlyList<PersonExportRow> rows = await userReadService.GetPeopleForExportAsync(companyId.Value, filter, cancellationToken);

        string filterDescription = await DescribeFilterAsync(request);
        DateTime generatedAt = AppTimeZone.ToTurkeyTime(DateTime.UtcNow);
        byte[]? logo = await LoadCompanyLogoAsync(company, cancellationToken);

        byte[] content = excelExporter.Export(new PeopleExcelReport(company.Name, filterDescription, generatedAt, rows, logo));

        // Dosya adında Türkçe karakter yok: her işletim sisteminde ve e-posta ekinde sorunsuz
        string fileName = $"Kisiler_{company.Code}_{generatedAt:yyyy-MM-dd}.xlsx";

        return BaseResult<ExportFileResult>.Success(new ExportFileResult(content, fileName, ExcelContentType));
    }

    // Şirket logosu (YENİ). Yoksa, SVG ise ya da okunamazsa null: dosya logosuz oluşur, dışa aktarma bozulmaz.
    private async Task<byte[]?> LoadCompanyLogoAsync(Company company, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(company.LogoUrl))
        {
            return null;
        }

        try
        {
            ImageFile? logo = await imageStorage.DownloadCompanyLogoAsync(company.LogoUrl, cancellationToken);
            if (logo is null || !EmbeddableImageTypes.Contains(logo.ContentType))
            {
                return null;
            }

            return logo.Content;
        }
        catch (Exception exception)
        {
            // Azure'a ulaşılamadı gibi durumlar: kayda yaz, logosuz devam et
            logger.LogWarning(exception, "Şirket logosu Excel'e eklenemedi: {CompanyId}", company.Id);
            return null;
        }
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