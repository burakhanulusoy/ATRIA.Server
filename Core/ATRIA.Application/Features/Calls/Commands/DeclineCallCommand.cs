using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Calls.Commands;

// Aranan reddeder: arayana "şu an cevap veremiyor", sohbete "reddetti" notu
public record DeclineCallCommand(Guid Id) : IRequest<BaseResult<bool>>;