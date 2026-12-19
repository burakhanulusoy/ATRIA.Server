using ATRIA.Application.Base;
using ATRIA.Application.Features.Companies.Results;
using MediatR;

namespace ATRIA.Application.Features.Companies.Queries;

// GET /api/admin/companies/{id}
public record GetCompanyDetailQuery(Guid Id) : IRequest<BaseResult<CompanyDetailResult>>;