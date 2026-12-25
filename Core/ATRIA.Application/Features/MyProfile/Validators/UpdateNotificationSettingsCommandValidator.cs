using ATRIA.Application.Features.MyProfile.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.MyProfile.Validators;

// Beş anahtar da gönderilmeli: eksik alan sessizce "kapalı" olmasın
public class UpdateNotificationSettingsCommandValidator : AbstractValidator<UpdateNotificationSettingsCommand>
{
    private const string Missing = "Bütün bildirim ayarlarını gönder.";

    public UpdateNotificationSettingsCommandValidator()
    {
        RuleFor(x => x.MessageSoundEnabled).NotNull().WithMessage(Missing);
        RuleFor(x => x.MeetingAlertsEnabled).NotNull().WithMessage(Missing);
        RuleFor(x => x.MuteDuringMeetings).NotNull().WithMessage(Missing);
        RuleFor(x => x.DesktopNotificationsEnabled).NotNull().WithMessage(Missing);
        RuleFor(x => x.NotificationSoundEnabled).NotNull().WithMessage(Missing);



    }
}