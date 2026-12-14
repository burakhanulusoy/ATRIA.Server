using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Calls.Commands;
using ATRIA.Application.Features.Calls.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Calls.Handlers;

// Arayan çalarken vazgeçti ya da Angular'ın 30 saniye sayacı doldu: cevapsız (arananda okunmamış "Cevapsız görüntülü arama")
public class CancelCallHandler(
    IRepository<Call> callRepository,
    CallFinisher callFinisher,
    ICurrentUserService currentUser) : IRequestHandler<CancelCallCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(CancelCallCommand request, CancellationToken cancellationToken)
    {
        Call? call = await callRepository.GetByIdAsync(request.Id);
        if (call is null || call.CallerId != currentUser.UserId)
        {
            return BaseResult<bool>.NotFound("Arama bulunamadı.");
        }

        if (call.Status != CallStatus.Ringing)
        {
            return BaseResult<bool>.Conflict("Arama artık çalmıyor.");
        }

        await callFinisher.FinishAsync(call, CallEndReason.Cancelled, currentUser.UserId, cancellationToken);
        return BaseResult<bool>.Success(true);
    }
}