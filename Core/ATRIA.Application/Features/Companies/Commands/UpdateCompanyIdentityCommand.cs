using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Companies.Commands;

// PUT /api/admin/companies/{id}: şirket kimliği. Id adresten gelir (gövdedeki yok sayılır). Şirket kodu değişmez.
// Telefon, e-posta ve adresi şirketin müdürü de Şirket bilgileri'nden değiştirebilir; ad, sektör ve vergi bilgileri sadece burada.
public record UpdateCompanyIdentityCommand(
    Guid Id,
    string Name,
    string Sector,
    string TaxOffice,
    string TaxNumber,
    string Phone,
    string Email,
    string Address) : IRequest<BaseResult<bool>>, ICompanyIdentity;