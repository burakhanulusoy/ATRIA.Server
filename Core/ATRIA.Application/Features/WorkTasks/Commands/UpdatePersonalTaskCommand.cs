using ATRIA.Application.Base;
using ATRIA.Application.Features.WorkTasks.Results;
using MediatR;

namespace ATRIA.Application.Features.WorkTasks.Commands;

public record UpdatePersonalTaskCommand(Guid Id, string Title, string? Note, DateOnly DueDate) : IRequest<BaseResult<WorkTaskResult>>;