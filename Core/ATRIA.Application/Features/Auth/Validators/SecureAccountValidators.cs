using ATRIA.Application.Features.Auth.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.Auth.Validators;

// Bağlantıdaki bilet: 32 bayt Base64Url (43 karakter). Bozuk ya da uzun değer veritabanına gitmeden döner.
public class PreviewSecureAccountCommandValidator : AbstractValidator<PreviewSecureAccountCommand>
{
    public PreviewSecureAccountCommandValidator()
    {
        RuleFor(x => x.Token).ValidLinkToken();
    }
}

public class ConfirmSecureAccountCommandValidator : AbstractValidator<ConfirmSecureAccountCommand>
{
    public ConfirmSecureAccountCommandValidator()
    {
        RuleFor(x => x.Token).ValidLinkToken();
    }
}

public class DismissSecureAccountCommandValidator : AbstractValidator<DismissSecureAccountCommand>
{
    public DismissSecureAccountCommandValidator()
    {
        RuleFor(x => x.Token).ValidLinkToken();
    }
}

public static class SecureAccountRules
{
    public static IRuleBuilderOptions<T, string> ValidLinkToken<T>(this IRuleBuilder<T, string> rule)
    {
        return rule
            .NotEmpty().WithMessage("Bağlantı eksik. E-postadaki bağlantıyı yeniden açın.")
            .MaximumLength(100).WithMessage("Bağlantı geçerli değil.");
    }
}