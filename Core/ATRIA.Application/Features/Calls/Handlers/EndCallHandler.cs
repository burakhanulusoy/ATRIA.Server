using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Calls.Commands;
using ATRIA.Application.Features.Calls.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Calls.Handlers;

// "Kapat" (süren görüşmede, iki taraftan biri): ikisi için de biter, sohbete "Görüntülü görüşme · X dk"
// Çalarken kapatmak için: arayan /cancel, aranan /decline.
public class EndCallHandler(
    IRepository<Call> callRepository,
    CallFinisher callFinisher,
    ICurrentUserService currentUser) : IRequestHandler<EndCallCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(EndCallCommand request, CancellationToken cancellationToken)
    {
        Call? call = await callRepository.GetByIdAsync(request.Id);
        if (call is null || (call.CallerId != currentUser.UserId && call.CalleeId != currentUser.UserId))
        {
            return BaseResult<bool>.NotFound("Arama bulunamadı.");
        }

        if (call.Status == CallStatus.Ringing)
        {
            return BaseResult<bool>.Conflict("Arama henüz açılmadı.");
        }

        if (call.Status == CallStatus.Ended)
        {
            return BaseResult<bool>.Conflict("Arama zaten sona erdi.");
        }

        await callFinisher.FinishAsync(call, CallEndReason.HungUp, currentUser.UserId, cancellationToken);
        return BaseResult<bool>.Success(true);
    }
}