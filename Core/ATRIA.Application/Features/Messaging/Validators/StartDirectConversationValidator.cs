using ATRIA.Application.Features.Messaging.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.Messaging.Validators;

public class StartDirectConversationValidator : AbstractValidator<StartDirectConversationCommand>
{
    public StartDirectConversationValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("Kişi seçilmedi.");
    }
}