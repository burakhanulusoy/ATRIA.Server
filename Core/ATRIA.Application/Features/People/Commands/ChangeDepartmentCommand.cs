using ATRIA.Application.Base;
using ATRIA.Application.Features.People.Results;
using MediatR;

namespace ATRIA.Application.Features.People.Commands;

public record ChangeDepartmentCommand(Guid UserId, Guid DepartmentId) : IRequest<BaseResult<ManagerVacancyResult>>;