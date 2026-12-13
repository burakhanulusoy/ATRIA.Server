using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.WorkTasks.Commands;

public record DeletePersonalTaskCommand(Guid Id) : IRequest<BaseResult<bool>>;