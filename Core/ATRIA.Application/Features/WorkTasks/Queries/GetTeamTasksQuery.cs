using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.WorkTasks.Results;
using MediatR;

namespace ATRIA.Application.Features.WorkTasks.Queries;

// Ekibin görevleri (sadece toplantı görevleri). Departman yöneticisi kendi departmanını, müdür bütün departmanları görür;
// müdür DepartmentId ile tek departmana süzebilir.
public record GetTeamTasksQuery(Guid? DepartmentId, WorkTaskFilter? Filter, int? Page) : IRequest<BaseResult<PagedResult<TeamTaskResult>>>;