using ATRIA.Application.Base;
using ATRIA.Application.Features.MyProfile.Results;
using MediatR;

namespace ATRIA.Application.Features.MyProfile.Commands;

// Profilim > Bildirimler: beş anahtarın hepsi birlikte gönderilir (eksik alan kapalı sayılmasın diye zorunlu).
public record UpdateNotificationSettingsCommand : IRequest<BaseResult<ProfileNotificationSettings>>
{
    public bool? MessageSoundEnabled { get; init; }
    public bool? MeetingAlertsEnabled { get; init; }
    public bool? MuteDuringMeetings { get; init; }
    public bool? DesktopNotificationsEnabled { get; init; }
    public bool? NotificationSoundEnabled { get; init; }
}