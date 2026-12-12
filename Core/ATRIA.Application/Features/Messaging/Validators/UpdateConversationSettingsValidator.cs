using ATRIA.Application.Features.Messaging.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.Messaging.Validators;

public class UpdateConversationSettingsValidator : AbstractValidator<UpdateConversationSettingsCommand>
{
    public UpdateConversationSettingsValidator()
    {
        RuleFor(x => x)
            .Must(x => x.IsMuted.HasValue || x.IsPinned.HasValue)
            .WithMessage("Değiştirilecek bir ayar seçilmedi.");
    }
}