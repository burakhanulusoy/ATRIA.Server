using ATRIA.Application.Features.MyProfile.Commands;
using ATRIA.Application.Features.MyProfile.Helpers;
using FluentValidation;

namespace ATRIA.Application.Features.MyProfile.Validators;

// Profilim > E-postayı değiştir alan kuralları ("sen" dili). Yeni adresin biçimi her adımda aynı kurala bakar.
public class RequestEmailChangeCodeCommandValidator : AbstractValidator<RequestEmailChangeCodeCommand>
{
    public RequestEmailChangeCodeCommandValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty().WithMessage("Mevcut şifreni yaz.");
        RuleFor(x => x.NewEmail).ValidNewEmail();
    }
}

public class VerifyEmailChangePhoneCommandValidator : AbstractValidator<VerifyEmailChangePhoneCommand>
{
    public VerifyEmailChangePhoneCommandValidator()
    {
        RuleFor(x => x.Code).SixDigitCode("Telefonuna gelen kodu yaz.");
        RuleFor(x => x.NewEmail).ValidNewEmail();
    }
}

public class ResendEmailChangeCodeCommandValidator : AbstractValidator<ResendEmailChangeCodeCommand>
{
    public ResendEmailChangeCodeCommandValidator()
    {
        RuleFor(x => x.NewEmail).ValidNewEmail();
    }
}

public class ConfirmEmailChangeCommandValidator : AbstractValidator<ConfirmEmailChangeCommand>
{
    public ConfirmEmailChangeCommandValidator()
    {
        RuleFor(x => x.Code).SixDigitCode("Yeni adresine gelen kodu yaz.");
        RuleFor(x => x.NewEmail).ValidNewEmail();
    }
}

// Ortak kurallar
public static class EmailChangeRules
{
    public static IRuleBuilderOptions<T, string> ValidNewEmail<T>(this IRuleBuilder<T, string> rule)
    {
        return rule
            .NotEmpty().WithMessage("Yeni e-posta adresini yaz.")
            .MaximumLength(256).WithMessage("E-posta adresi en fazla 256 karakter olabilir.")
            .EmailAddress().WithMessage(ProfileMessages.EmailInvalid);
    }

    public static IRuleBuilderOptions<T, string> SixDigitCode<T>(this IRuleBuilder<T, string> rule, string emptyMessage)
    {
        return rule
            .NotEmpty().WithMessage(emptyMessage)
            .Matches(@"^\d{6}$").WithMessage("Kod 6 haneli olmalı.");
    }
}