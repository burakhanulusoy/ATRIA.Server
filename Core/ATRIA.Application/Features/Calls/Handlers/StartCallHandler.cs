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

// "Görüntülü ara" (özel sohbetten). Arayan hemen LiveKit odasına girer; arananın bütün sekmelerinde çalar.
// 30 saniye sayacını Angular tutar; sekme kapanırsa diye 45. saniyede sunucu kontrol eder (CallRingTimeoutJob).
// Bu adımda (8a) sadece "ikisinden birinin zaten açık bir araması var mı?" bakılır. Çevrimdışı, izinli ve toplantıdaki
// kişi kontrolleri ile "Görüşmede" durumu 8b'de.
public class StartCallHandler(
    UserManager<AppUser> userManager,
    IRepository<Conversation> conversationRepository,
    IRepository<Call> callRepository,
    ILiveKitService liveKit,
    ICallJobScheduler jobScheduler,
    CallNotificationService notifications,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser) : IRequestHandler<StartCallCommand, BaseResult<CallJoinResult>>
{
    public async Task<BaseResult<CallJoinResult>> Handle(StartCallCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not Guid userId || currentUser.CompanyId is not Guid companyId)
        {
            return BaseResult<CallJoinResult>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        AppUser? caller = await userManager.FindByIdAsync(userId.ToString());
        if (caller is null)
        {
            return BaseResult<CallJoinResult>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        // Sadece özel sohbetten ve sadece sohbetin üyesi arar (kanaldan arama yok)
        Conversation? conversation = await conversationRepository.GetByIdAsync(request.ConversationId, c => c.Members);
        if (conversation is null || conversation.Type != ConversationType.Direct || conversation.Members.All(m => m.UserId != userId))
        {
            return BaseResult<CallJoinResult>.NotFound("Sohbet bulunamadı.");
        }

        Guid calleeId = conversation.Members.First(m => m.UserId != userId).UserId;
        AppUser? callee = await userManager.FindByIdAsync(calleeId.ToString());
        if (callee is null || callee.Status == AccountStatus.Closed)
        {
            return BaseResult<CallJoinResult>.Conflict("Bu kişinin hesabı kapatıldığı için arama yapılamaz.");
        }

        // Aynı anda tek arama: çalan ya da süren
        if (await HasOpenCallAsync(userId))
        {
            return BaseResult<CallJoinResult>.Conflict("Zaten bir görüşmedesiniz.");
        }

        if (await HasOpenCallAsync(calleeId))
        {
            return BaseResult<CallJoinResult>.Conflict($"{callee.FirstName} şu an başka bir görüşmede.");
        }

        var call = new Call
        {
            CompanyId = companyId,
            ConversationId = conversation.Id,
            CallerId = userId,
            CalleeId = calleeId,
            Status = CallStatus.Ringing
        };

        // Oda KAYITTAN ÖNCE açılır: LiveKit'e ulaşılamazsa arama hiç başlamaz (sohbete yanlış "cevapsız" notu düşmez).
        // Oda adı Id'den türer; Id nesne oluşurken üretildiği için kayıttan önce belli.
        string roomName = CallRoomNames.For(call.Id);
        await liveKit.EnsureRoomAsync(roomName, CallRules.MaxParticipants, cancellationToken);

        callRepository.Add(call);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        jobScheduler.ScheduleRingTimeoutCheck(companyId, call.Id, CallRules.ServerRingTimeout);
        await notifications.IncomingAsync(call, caller);

        LiveKitJoinInfo joinInfo = liveKit.CreateJoinInfo(roomName, userId, caller.FullName);
        return BaseResult<CallJoinResult>.Success(new CallJoinResult
        {
            CallId = call.Id,
            ConversationId = conversation.Id,
            Status = call.Status,
            RoomName = roomName,
            ServerUrl = joinInfo.ServerUrl,
            Token = joinInfo.Token
        });
    }

    private async Task<bool> HasOpenCallAsync(Guid userId)
    {
        return await callRepository.AnyAsync(c => c.Status != CallStatus.Ended && (c.CallerId == userId || c.CalleeId == userId));
    }
}