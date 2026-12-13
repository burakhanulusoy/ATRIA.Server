using ATRIA.Application.Base;
using ATRIA.Application.Features.WorkTasks.Results;
using MediatR;

namespace ATRIA.Application.Features.WorkTasks.Queries;

// Tek görev (görev kartı)
public record GetTaskQuery(Guid Id) : IRequest<BaseResult<WorkTaskResult>>;