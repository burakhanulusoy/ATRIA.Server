using ATRIA.Application.Features.Messaging.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.Messaging.Validators;

public class MarkConversationReadValidator : AbstractValidator<MarkConversationReadCommand>
{
    public MarkConversationReadValidator()
    {
        RuleFor(x => x.Sequence)
            .GreaterThan(0).WithMessage("Geçersiz mesaj numarası.");
    }
}