using ATRIA.Application.Base;
using ATRIA.Application.Features.Companies.Results;
using MediatR;

namespace ATRIA.Application.Features.Companies.Queries;

// GET /api/admin/companies/preview?name=&managerFirstName=&managerLastName=
// "Sistemin oluşturacakları" kartı: form doldukça şirket kodu örneği ve müdürün kullanıcı adı.
// Alanların hepsi isteğe bağlı: boş alanın sonucu null döner (kart o satırı "—" gösterir).
public record PreviewCompanyQuery(string? Name, string? ManagerFirstName, string? ManagerLastName)
    : IRequest<BaseResult<CompanyPreviewResult>>;