using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.MyProfile.Commands;
using ATRIA.Application.Features.MyProfile.Results;
using ATRIA.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.MyProfile.Handlers;

// Profilim > Bildirimler: beş anahtarı kaydeder. Backend sadece saklar, uygulayan Angular'dır; işlem kaydına girmez.
// Kararlar: proje notları, "Profilim P9 kararları (19 Aralık 2026)".
public class UpdateNotificationSettingsHandler(
    UserManager<AppUser> userManager,
    ICurrentUserService currentUser) : IRequestHandler<UpdateNotificationSettingsCommand, BaseResult<ProfileNotificationSettings>>
{
    public async Task<BaseResult<ProfileNotificationSettings>> Handle(UpdateNotificationSettingsCommand request, CancellationToken cancellationToken)
    {
        AppUser? user = await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString());
        if (user is null)
        {
            return BaseResult<ProfileNotificationSettings>.Unauthorized("Oturumun sona erdi. Lütfen tekrar giriş yap.");
        }

        // Validator beşinin de dolu olduğunu garanti eder
        user.MessageSoundEnabled = request.MessageSoundEnabled!.Value;
        user.MeetingAlertsEnabled = request.MeetingAlertsEnabled!.Value;
        user.MuteDuringMeetings = request.MuteDuringMeetings!.Value;
        user.DesktopNotificationsEnabled = request.DesktopNotificationsEnabled!.Value;
        user.NotificationSoundEnabled = request.NotificationSoundEnabled!.Value;

        IdentityResult saved = await userManager.UpdateAsync(user);
        if (!saved.Succeeded)
        {
            return BaseResult<ProfileNotificationSettings>.Fail(saved.Errors);
        }

        return BaseResult<ProfileNotificationSettings>.Success(new ProfileNotificationSettings(
            user.MessageSoundEnabled,
            user.MeetingAlertsEnabled,
            user.MuteDuringMeetings,
            user.DesktopNotificationsEnabled,
            user.NotificationSoundEnabled));
    }
}