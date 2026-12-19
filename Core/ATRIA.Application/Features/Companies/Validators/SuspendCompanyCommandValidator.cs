using ATRIA.Application.Features.Companies.Commands;
using ATRIA.Domain.Enums;
using FluentValidation;

namespace ATRIA.Application.Features.Companies.Validators;

public class SuspendCompanyCommandValidator : AbstractValidator<SuspendCompanyCommand>
{
    public SuspendCompanyCommandValidator()
    {
        RuleFor(x => x.Reason)
            .IsInEnum().WithMessage("Geçerli bir neden seçin.")
            .NotEqual(CompanySuspensionReason.SubscriptionExpired).WithMessage("Bu neden sadece otomatik askıya almada kullanılır.");

        RuleFor(x => x.Note)
            .NotEmpty().WithMessage("\"Diğer\" seçildiğinde not zorunludur.")
            .When(x => x.Reason == CompanySuspensionReason.Other);

        RuleFor(x => x.Note)
            .MaximumLength(500).WithMessage("Not en fazla 500 karakter olabilir.");
    }
}