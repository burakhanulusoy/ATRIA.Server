using ATRIA.Application.Features.MyProfile.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.MyProfile.Validators;

// Profilim > Telefonu değiştir alan kuralları ("sen" dili). Yeni numaranın biçimi her adımda aynı kurala bakar;
// 6 haneli kod kuralı EmailChangeRules'ta ortak.
public class RequestPhoneChangeCodeCommandValidator : AbstractValidator<RequestPhoneChangeCodeCommand>
{
    public RequestPhoneChangeCodeCommandValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty().WithMessage("Mevcut şifreni yaz.");
        RuleFor(x => x.NewPhoneNumber).ValidNewPhone();
    }
}

public class VerifyPhoneChangeEmailCommandValidator : AbstractValidator<VerifyPhoneChangeEmailCommand>
{
    public VerifyPhoneChangeEmailCommandValidator()
    {
        RuleFor(x => x.Code).SixDigitCode("E-postana gelen kodu yaz.");
        RuleFor(x => x.NewPhoneNumber).ValidNewPhone();
    }
}

public class ResendPhoneChangeCodeCommandValidator : AbstractValidator<ResendPhoneChangeCodeCommand>
{
    public ResendPhoneChangeCodeCommandValidator()
    {
        RuleFor(x => x.NewPhoneNumber).ValidNewPhone();
    }
}

public class ConfirmPhoneChangeCommandValidator : AbstractValidator<ConfirmPhoneChangeCommand>
{
    public ConfirmPhoneChangeCommandValidator()
    {
        RuleFor(x => x.Code).SixDigitCode("Yeni numarana gelen kodu yaz.");
        RuleFor(x => x.NewPhoneNumber).ValidNewPhone();
    }
}

public static class PhoneChangeRules
{
    // Sadece Türkiye cep numarası: +90 ve 5 ile başlayan 10 hane (Bilgileri düzenle ile aynı biçim)
    public static IRuleBuilderOptions<T, string> ValidNewPhone<T>(this IRuleBuilder<T, string> rule)
    {
        return rule
            .NotEmpty().WithMessage("Yeni cep telefonu numaranı yaz.")
            .Matches(@"^\+905\d{9}$").WithMessage("Sadece Türkiye cep numarası: 5 ile başlayan 10 hane.");
    }
}