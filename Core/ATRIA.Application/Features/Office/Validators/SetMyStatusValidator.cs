using ATRIA.Application.Features.Office.Commands;
using ATRIA.Domain.Enums;
using FluentValidation;

namespace ATRIA.Application.Features.Office.Validators;

public class SetMyStatusValidator : AbstractValidator<SetMyStatusCommand>
{
    // Elle seçilebilenler. Toplantıda, Uzakta, İzinli ve Çevrimdışı OTOMATİK; kimse kendini "Toplantıda" yapamaz.
    private static readonly PresenceStatus[] Selectable = [PresenceStatus.Available, PresenceStatus.Busy, PresenceStatus.InField];

    public SetMyStatusValidator()
    {
        RuleFor(x => x.Status)
            .Must(status => Selectable.Contains(status))
            .WithMessage("Sadece Müsait, Meşgul veya Sahada seçilebilir.");
    }
}