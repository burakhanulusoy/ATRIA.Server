using ATRIA.Application.Features.Messaging.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.Messaging.Validators;

public class EditMessageValidator : AbstractValidator<EditMessageCommand>
{
    public EditMessageValidator()
    {
        // Gönderme kurallarının aynısı (aynı sınır sabiti)
        RuleFor(x => x.Content)
            .Must(content => !string.IsNullOrWhiteSpace(content)).WithMessage("Mesaj boş olamaz.")
            .MaximumLength(SendMessageValidator.MaxLength).WithMessage($"Mesaj en fazla {SendMessageValidator.MaxLength} karakter olabilir.");
    }
}