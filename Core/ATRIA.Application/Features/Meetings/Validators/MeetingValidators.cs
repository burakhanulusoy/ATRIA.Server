using ATRIA.Application.Features.Meetings.Commands;
using ATRIA.Domain.Enums;
using FluentValidation;

namespace ATRIA.Application.Features.Meetings.Validators;

public class StartMeetingValidator : AbstractValidator<StartMeetingCommand>
{
    private const int MaxInvitees = 49;   // Kapasite en fazla 50: açan + 49 kişi

    public StartMeetingValidator()
    {
        RuleFor(x => x.Title)
            .MaximumLength(120).WithMessage("Toplantı başlığı en fazla 120 karakter olabilir.");

        RuleFor(x => x.Type)
            .IsInEnum().WithMessage("Toplantı türü geçersiz.");

        RuleFor(x => x.InviteeIds)
            .Must(ids => ids is null || ids.Count <= MaxInvitees).WithMessage($"En fazla {MaxInvitees} kişi davet edilebilir.");

        // Gizli toplantıya kimse istek gönderemez: davetsiz gizli toplantı anlamsız olur
        RuleFor(x => x.InviteeIds)
            .Must(ids => ids is not null && ids.Count > 0)
            .When(x => x.Type == MeetingType.Secret)
            .WithMessage("Gizli toplantı için en az bir kişi davet edin.");
    }
}

public class InviteToMeetingValidator : AbstractValidator<InviteToMeetingCommand>
{
    public InviteToMeetingValidator()
    {
        RuleFor(x => x.UserIds)
            .NotEmpty().WithMessage("Davet edilecek kişiyi seçin.")
            .Must(ids => ids.Count <= 49).WithMessage("En fazla 49 kişi davet edilebilir.");
    }
}