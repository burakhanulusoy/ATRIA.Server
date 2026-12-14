using ATRIA.Application.Base;
using ATRIA.Application.Features.Calls.Results;
using MediatR;

namespace ATRIA.Application.Features.Calls.Commands;

// Aranan aramayı açar (bütün sekmelerinde çalma durur)
public record AcceptCallCommand(Guid Id) : IRequest<BaseResult<CallJoinResult>>;