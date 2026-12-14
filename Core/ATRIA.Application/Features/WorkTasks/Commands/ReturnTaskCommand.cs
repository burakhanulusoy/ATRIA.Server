using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.WorkTasks.Commands;

// Onaylama, iade et (not zorunlu): görev tekrar "Yapılacak" olur, not kişiye gider
public record ReturnTaskCommand(Guid Id, string Note) : IRequest<BaseResult<bool>>;