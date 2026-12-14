using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Calls.Helpers;
using ATRIA.Application.Features.Calls.Queries;
using ATRIA.Application.Features.Calls.Results;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Calls.Handlers;

// Kişinin şu an çalan ya da süren araması. Sayfa yenilenince Angular bunu sorar:
//   aranan ve çalıyor -> "arıyor" penceresi; arayan ve çalıyor -> "aranıyor..." ekranı (odaya tekrar girer);
//   sürüyor -> görüşme ekranı (odaya tekrar girer).
public class GetCurrentCallHandler(
    IRepository<Call> callRepository,
    ILiveKitService liveKit,
    ICurrentUserService currentUser) : IRequestHandler<GetCurrentCallQuery, BaseResult<CurrentCallResult?>>
{
    public async Task<BaseResult<CurrentCallResult?>> Handle(GetCurrentCallQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not Guid userId)
        {
            return BaseResult<CurrentCallResult?>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        Call? call = await callRepository.GetFirstAsync(
            c => c.Status != CallStatus.Ended && (c.CallerId == userId || c.CalleeId == userId),
            c => c.Caller,
            c => c.Callee);

        if (call is null)
        {
            return BaseResult<CurrentCallResult?>.Success(null);
        }

        bool isCaller = call.CallerId == userId;
        AppUser me = isCaller ? call.Caller : call.Callee;
        AppUser partner = isCaller ? call.Callee : call.Caller;

        var result = new CurrentCallResult
        {
            CallId = call.Id,
            ConversationId = call.ConversationId,
            Status = call.Status,
            IsCaller = isCaller,
            PartnerId = partner.Id,
            PartnerName = partner.FullName,
            StartedAt = call.CreatedAt,
            AnsweredAt = call.AnsweredAt
        };

        // Odada olması gereken: süren görüşmenin iki tarafı ya da çalan aramanın arayanı (aranan önce "Aç" demeli)
        if (call.Status == CallStatus.Active || isCaller)
        {
            string roomName = CallRoomNames.For(call.Id);
            LiveKitJoinInfo joinInfo = liveKit.CreateJoinInfo(roomName, me.Id, me.FullName);
            result.RoomName = roomName;
            result.ServerUrl = joinInfo.ServerUrl;
            result.Token = joinInfo.Token;
        }

        return BaseResult<CurrentCallResult?>.Success(result);
    }
}