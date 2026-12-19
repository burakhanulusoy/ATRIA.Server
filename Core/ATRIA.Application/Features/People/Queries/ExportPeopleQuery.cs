using ATRIA.Application.Base;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.People.Queries;

// GET /api/people/export?search=&departmentId=&role=&status=&secured=  (liste ekranıyla aynı filtreler, sayfasız)
public record ExportPeopleQuery(
    string? Search,
    Guid? DepartmentId,
    string? Role,
    AccountStatus? Status,
    bool? Secured) : IRequest<BaseResult<ExportFileResult>>;