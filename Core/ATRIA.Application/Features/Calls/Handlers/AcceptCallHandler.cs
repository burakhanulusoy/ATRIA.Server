using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Calls.Commands;
using ATRIA.Application.Features.Calls.Helpers;
using ATRIA.Application.Features.Calls.Results;
using ATRIA.Application.Features.Calls.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Calls.Handlers;

// "Aç": arama sürmeye başlar, aranan odaya girer. İki tarafa CallAccepted (arananın diğer sekmelerinde çalma durur),
// ikisi de ofiste "Görüşmede" görünür.
public class AcceptCallHandler(
    UserManager<AppUser> userManager,
    IRepository<Call> callRepository,
    ILiveKitService liveKit,
    CallNotificationService notifications,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser) : IRequestHandler<AcceptCallCommand, BaseResult<CallJoinResult>>
{
    public async Task<BaseResult<CallJoinResult>> Handle(AcceptCallCommand request, CancellationToken cancellationToken)
    {
        Call? call = await callRepository.GetByIdAsync(request.Id);
        if (call is null || call.CalleeId != currentUser.UserId)
        {
            return BaseResult<CallJoinResult>.NotFound("Arama bulunamadı.");
        }

        if (call.Status == CallStatus.Active)
        {
            return BaseResult<CallJoinResult>.Conflict("Bu aramayı başka bir sekmede açtınız.");
        }

        if (call.Status == CallStatus.Ended)
        {
            return BaseResult<CallJoinResult>.Conflict("Arama sona erdi.");
        }

        AppUser? callee = await userManager.FindByIdAsync(call.CalleeId.ToString());
        if (callee is null)
        {
            return BaseResult<CallJoinResult>.NotFound("Arama bulunamadı.");
        }

        call.Status = CallStatus.Active;
        call.AnsweredAt = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await notifications.AcceptedAsync(call);

        await notifications.PresenceChangedAsync(call);   // İkisi de "Görüşmede"

        string roomName = CallRoomNames.For(call.Id);
        LiveKitJoinInfo joinInfo = liveKit.CreateJoinInfo(roomName, callee.Id, callee.FullName);
        return BaseResult<CallJoinResult>.Success(new CallJoinResult
        {
            CallId = call.Id,
            ConversationId = call.ConversationId,
            Status = call.Status,
            RoomName = roomName,
            ServerUrl = joinInfo.ServerUrl,
            Token = joinInfo.Token
        });
    }
}