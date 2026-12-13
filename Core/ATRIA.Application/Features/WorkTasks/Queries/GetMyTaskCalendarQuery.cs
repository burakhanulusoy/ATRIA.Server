using ATRIA.Application.Base;
using ATRIA.Application.Features.WorkTasks.Results;
using MediatR;

namespace ATRIA.Application.Features.WorkTasks.Queries;

// Görevlerim aylık takvimi: o ay biten bütün görevler (yapılanlar dahil, yeşil görünür)
public record GetMyTaskCalendarQuery(int Year, int Month) : IRequest<BaseResult<MyTaskCalendarResult>>;