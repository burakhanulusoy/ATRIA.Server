using ATRIA.Application.Base;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Companies.Commands;

// POST /api/admin/companies/{id}/reactivate (gövde yok). Cevap: şirketin yeni durumu (Active ya da Setup).
public record ReactivateCompanyCommand(Guid Id) : IRequest<BaseResult<CompanyStatus>>;