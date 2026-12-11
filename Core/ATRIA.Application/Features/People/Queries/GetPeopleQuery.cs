using ATRIA.Application.Base;
using ATRIA.Application.Features.People.Results;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.People.Queries;

// GET /api/people?search=...&departmentId=...&role=Employee&status=Active&page=1&pageSize=10
// Hepsi isteğe bağlı. Page ve PageSize boşsa 1 ve 10 kabul edilir.
public record GetPeopleQuery(
    string? Search,
    Guid? DepartmentId,
    string? Role,
    AccountStatus? Status,
    int? Page,
    int? PageSize) : IRequest<BaseResult<PeoplePageResult>>;