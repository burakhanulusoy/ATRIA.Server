using ATRIA.Application.Features.MeetingNotes.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.MeetingNotes.Validators;

public class DecideMeetingNotesCommandValidator : AbstractValidator<DecideMeetingNotesCommand>
{
    public DecideMeetingNotesCommandValidator()
    {
        RuleFor(x => x.Accepted).NotNull().WithMessage("Cevap belirtilmeli.");

        // Kabul bir yazıya verilir: hangi sürüm olduğu bilinmeli
        RuleFor(x => x.NoticeVersion)
            .NotNull().WithMessage("Kabul edilen yazının sürümü belirtilmeli.")
            .When(x => x.Accepted == true);
    }
}