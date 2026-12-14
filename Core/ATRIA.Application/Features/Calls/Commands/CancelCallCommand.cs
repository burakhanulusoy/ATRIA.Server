using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Calls.Commands;

// Arayan çalarken vazgeçer (ya da Angular'ın 30 saniye sayacı doldu): cevapsız
public record CancelCallCommand(Guid Id) : IRequest<BaseResult<bool>>;