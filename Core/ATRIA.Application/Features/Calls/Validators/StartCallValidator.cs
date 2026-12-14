using ATRIA.Application.Features.Calls.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.Calls.Validators;

public class StartCallValidator : AbstractValidator<StartCallCommand>
{
    public StartCallValidator()
    {
        RuleFor(x => x.ConversationId)
            .NotEmpty().WithMessage("Sohbet seçilmedi.");
    }
}