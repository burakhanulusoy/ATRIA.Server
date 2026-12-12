using ATRIA.Application.Base;
using ATRIA.Application.Features.Leaves.Results;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Commands;

// İK, başlamış bir iznin bitiş tarihini öne çeker (çalışan erken döndü). Gün sayısı yeniden hesaplanır.
public record ShortenLeaveRequestCommand(
    Guid LeaveRequestId,
    DateOnly NewEndDate,
    string? Reason) : IRequest<BaseResult<LeaveRequestResult>>;