using ATRIA.Application.Base;
using ATRIA.Application.Features.WorkTasks.Results;
using MediatR;

namespace ATRIA.Application.Features.WorkTasks.Queries;

// Filtre düğmelerinin yanındaki sayılar
public record GetMyTaskSummaryQuery : IRequest<BaseResult<WorkTaskSummaryResult>>;