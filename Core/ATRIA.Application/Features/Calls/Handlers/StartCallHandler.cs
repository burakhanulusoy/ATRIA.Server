using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Calls.Commands;
using ATRIA.Application.Features.Calls.Helpers;
using ATRIA.Application.Features.Calls.Results;
using ATRIA.Application.Features.Calls.Services;
using ATRIA.Application.Features.Office.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Calls.Handlers;

// "Görüntülü ara" (özel sohbetten). Arayan hemen LiveKit odasına girer; arananın bütün sekmelerinde çalar.
// 30 saniye sayacını Angular tutar; sekme kapanırsa diye 45. saniyede sunucu kontrol eder (CallRingTimeoutJob).
// Kim aranamaz (14 Aralık 2026 kararları): çevrimdışı, bugün izinli, toplantıda ya da başka bir görüşmede olan.
// Meşgul ve Uzakta görünen aranabilir (Meşgul'de "yine de aransın mı?" sorusunu Angular sorar).
// Arayan da görüşmedeyken ya da toplantıdayken arayamaz (toplantı görüşmeden önemli).
public class StartCallHandler(
    UserManager<AppUser> userManager,
    IRepository<Conversation> conversationRepository,
    IRepository<Call> callRepository,
    ILiveKitService liveKit,
    ICallJobScheduler jobScheduler,
    CallNotificationService notifications,
    PresenceService presenceService,
    IPresenceStore presenceStore,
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

        string? reason = await WhyCannotCallAsync(companyId, userId, callee, cancellationToken);
        if (reason is not null)
        {
            return BaseResult<CallJoinResult>.Conflict(reason);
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

    // Arama yapılamıyorsa kullanıcıya gösterilecek neden; yapılabiliyorsa null. Önce arayanın, sonra arananın durumu.
    private async Task<string?> WhyCannotCallAsync(Guid companyId, Guid callerId, AppUser callee, CancellationToken cancellationToken)
    {
        // ---------- Arayan ----------
        if (await HasOpenCallAsync(callerId))
        {
            return "Zaten bir görüşmedesiniz.";
        }

        IReadOnlySet<Guid> inMeeting = await presenceService.GetUsersInMeetingAsync(companyId, [callerId, callee.Id], cancellationToken);
        if (inMeeting.Contains(callerId))
        {
            return "Toplantıdayken arama yapamazsınız.";
        }

        // ---------- Aranan ----------
        IReadOnlySet<Guid> onLeave = await presenceService.GetUsersOnLeaveTodayAsync(companyId, [callee.Id], cancellationToken);
        if (onLeave.Contains(callee.Id))
        {
            return $"{callee.FirstName} bugün izinli.";
        }

        UserPresence presence = await presenceStore.GetUserPresenceAsync(companyId, callee.Id);
        if (!presence.IsOnline)
        {
            return $"{callee.FirstName} şu an çevrimiçi değil.";
        }

        if (inMeeting.Contains(callee.Id))
        {
            return $"{callee.FirstName} şu an toplantıda.";
        }

        if (await HasOpenCallAsync(callee.Id))
        {
            return $"{callee.FirstName} şu an başka bir görüşmede.";
        }

        return null;
    }

    // Çalan ya da süren araması var mı?
    private async Task<bool> HasOpenCallAsync(Guid userId)
    {
        return await callRepository.AnyAsync(c => c.Status != CallStatus.Ended && (c.CallerId == userId || c.CalleeId == userId));
    }
}