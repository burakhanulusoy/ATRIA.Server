using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Realtime;
using ATRIA.Application.Features.Office.Commands;
using ATRIA.Application.Features.Office.Helpers;
using ATRIA.Application.Features.Office.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Office.Handlers;

public class SetMyStatusHandler(
    UserManager<AppUser> userManager,
    IPresenceStore presenceStore,
    IOfficeNotifier officeNotifier,
    PresenceService presenceService,
    ICurrentUserService currentUser) : IRequestHandler<SetMyStatusCommand, BaseResult<PresenceStatus>>
{
    public async Task<BaseResult<PresenceStatus>> Handle(SetMyStatusCommand request, CancellationToken cancellationToken)
    {
        // Herkes SADECE kendi durumunu değiştirir: Id istekten değil token'dan
        AppUser? user = await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString());
        if (user is null || user.CompanyId is null)
        {
            return BaseResult<PresenceStatus>.NotFound("Kullanıcı bulunamadı.");
        }

        // 1) Kalıcı: veritabanına
        user.ChosenStatus = request.Status;
        IdentityResult result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return BaseResult<PresenceStatus>.Fail(result.Errors);
        }

        // 2) Durum seçmek de bir hareket: Uzakta'ysa geri döndü say
        UserPresence presence = await presenceStore.GetUserPresenceAsync(user.CompanyId.Value, user.Id);
        if (presence.IsOnline)
        {
            await presenceStore.RecordActivityAsync(user.CompanyId.Value, user.Id);
        }

        // Toplantıdaysa da öyle: seçim kaydedilir, toplantıdan çıkınca görünür
        IReadOnlySet<Guid> onLeave = await presenceService.GetUsersOnLeaveTodayAsync(user.CompanyId.Value, [user.Id], cancellationToken);
        IReadOnlySet<Guid> inMeeting = await presenceService.GetUsersInMeetingAsync(user.CompanyId.Value, [user.Id], cancellationToken);
        IReadOnlySet<Guid> inCall = await presenceService.GetUsersInCallAsync(user.CompanyId.Value, [user.Id], cancellationToken);
        PresenceStatus effective = PresenceRules.GetEffectiveStatus(
            onLeave.Contains(user.Id), presence.IsOnline, inMeeting.Contains(user.Id), inCall.Contains(user.Id), false, request.Status);

        // 3) Bağlıysa şirkete duyur (bağlı değilse zaten Çevrimdışı görünüyor, yayına gerek yok)
        if (presence.IsOnline)
        {
            await officeNotifier.PresenceChangedAsync(user.CompanyId.Value, user.Id, effective);
        }

        return BaseResult<PresenceStatus>.Success(effective);
    }
}