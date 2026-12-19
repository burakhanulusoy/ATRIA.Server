using ATRIA.Application.Base;
using ATRIA.Application.Features.Companies.Helpers;
using ATRIA.Application.Features.Companies.Results;
using MediatR;

namespace ATRIA.Application.Features.Companies.Queries;

// GET /api/admin/companies?search=&status=&page=
// search: şirket adı, kod ya da müdürün adı. status: All, Active, Trial, Expiring, Suspended, Setup (boşsa All).
public record GetCompaniesQuery(string? Search, CompanyListFilter? Status, int? Page)
    : IRequest<BaseResult<CompanyListResult>>;