using ATRIA.Application.Features.Auth.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.Auth.Validators;

// Şifremi unuttum ekranlarının alan kuralları. Şirket kodu boş olabilir (uygulama sahibi).
public class RequestPasswordResetCommandValidator : AbstractValidator<RequestPasswordResetCommand>
{
    public RequestPasswordResetCommandValidator()
    {
        RuleFor(x => x.CompanyCode).MaximumLength(20).WithMessage("Şirket kodu en fazla 20 karakter olabilir.");
        RuleFor(x => x.LoginName)
            .NotEmpty().WithMessage("Kullanıcı adınızı yazın.")
            .MaximumLength(100).WithMessage("Kullanıcı adı en fazla 100 karakter olabilir.");
    }
}

public class VerifyPasswordResetCommandValidator : AbstractValidator<VerifyPasswordResetCommand>
{
    public VerifyPasswordResetCommandValidator()
    {
        RuleFor(x => x.CompanyCode).MaximumLength(20).WithMessage("Şirket kodu en fazla 20 karakter olabilir.");
        RuleFor(x => x.LoginName).NotEmpty().WithMessage("Kullanıcı adınızı yazın.");
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Telefonunuza gelen kodu yazın.")
            .Matches(@"^\d{6}$").WithMessage("Kod 6 haneli olmalı.");
    }
}

public class CompletePasswordResetCommandValidator : AbstractValidator<CompletePasswordResetCommand>
{
    public CompletePasswordResetCommandValidator()
    {
        RuleFor(x => x.ResetToken).NotEmpty().WithMessage("Şifre sıfırlama süreniz doldu. Lütfen baştan başlayın.");
        RuleFor(x => x.NewPassword).StrongPassword();
        RuleFor(x => x.ConfirmPassword)
            .Equal(x => x.NewPassword).WithMessage("Şifreler birbiriyle aynı değil.");
    }
}