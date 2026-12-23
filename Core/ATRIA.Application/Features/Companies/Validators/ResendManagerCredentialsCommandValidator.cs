using ATRIA.Application.Features.Companies.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.Companies.Validators;

public class ResendManagerCredentialsCommandValidator : AbstractValidator<ResendManagerCredentialsCommand>
{
    public ResendManagerCredentialsCommandValidator()
    {
        RuleFor(x => x.ManagerEmail)
            .EmailAddress().WithMessage("Geçerli bir e-posta adresi girin.")
            .MaximumLength(256).WithMessage("E-posta en fazla 256 karakter olabilir.")
            .When(x => !string.IsNullOrWhiteSpace(x.ManagerEmail));

        RuleFor(x => x.ManagerPhone)
            .Matches(@"^\+905\d{9}$").WithMessage("Cep telefonu 5 ile başlayan 10 haneli olmalıdır.")
            .When(x => !string.IsNullOrWhiteSpace(x.ManagerPhone));
    }
}