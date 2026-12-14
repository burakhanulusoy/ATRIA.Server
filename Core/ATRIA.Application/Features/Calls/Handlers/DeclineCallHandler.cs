using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Calls.Commands;
using ATRIA.Application.Features.Calls.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Calls.Handlers;

// "Reddet" (aranan, çalarken): arayana "şu an cevap veremiyor", sohbete "reddetti" notu (14 Aralık 2026 kararı: açıkça yazar)
public class DeclineCallHandler(
    IRepository<Call> callRepository,
    CallFinisher callFinisher,
    ICurrentUserService currentUser) : IRequestHandler<DeclineCallCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(DeclineCallCommand request, CancellationToken cancellationToken)
    {
        Call? call = await callRepository.GetByIdAsync(request.Id);
        if (call is null || call.CalleeId != currentUser.UserId)
        {
            return BaseResult<bool>.NotFound("Arama bulunamadı.");
        }

        if (call.Status != CallStatus.Ringing)
        {
            return BaseResult<bool>.Conflict("Arama artık çalmıyor.");
        }

        await callFinisher.FinishAsync(call, CallEndReason.Declined, currentUser.UserId, cancellationToken);
        return BaseResult<bool>.Success(true);
    }
}