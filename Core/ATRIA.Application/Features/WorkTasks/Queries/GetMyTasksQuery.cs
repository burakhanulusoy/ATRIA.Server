using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.WorkTasks.Results;
using MediatR;

namespace ATRIA.Application.Features.WorkTasks.Queries;

// Görevlerim listesi: giriş yapan kişinin görevleri, 10'ar 10'ar. Filtre boşsa hepsi.
public record GetMyTasksQuery(WorkTaskFilter? Filter, int? Page) : IRequest<BaseResult<PagedResult<WorkTaskResult>>>;