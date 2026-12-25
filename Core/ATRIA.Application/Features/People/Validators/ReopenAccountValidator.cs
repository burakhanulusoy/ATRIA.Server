using ATRIA.Application.Features.People.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.People.Validators;

public class ReopenAccountValidator : AbstractValidator<ReopenAccountCommand>
{
    public ReopenAccountValidator()
    {
        // Diğer formlardaki kural: +90 ve 5 ile başlayan 10 hane
        RuleFor(x => x.PhoneNumber)
            .Matches(@"^\+905\d{9}$").WithMessage("Cep telefonu 5 ile başlayan 10 haneli olmalıdır.")
            .When(x => !string.IsNullOrWhiteSpace(x.PhoneNumber));
    }
}