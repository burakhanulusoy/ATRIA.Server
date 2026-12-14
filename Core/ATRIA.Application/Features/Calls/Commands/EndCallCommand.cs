using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Calls.Commands;

// Süren görüşmeyi kapat (iki taraftan biri): ikisi için de biter
public record EndCallCommand(Guid Id) : IRequest<BaseResult<bool>>;