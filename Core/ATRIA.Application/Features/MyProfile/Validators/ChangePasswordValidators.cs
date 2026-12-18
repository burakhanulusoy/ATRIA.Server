using ATRIA.Application.Features.Auth.Validators;
using ATRIA.Application.Features.MyProfile.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.MyProfile.Validators;

// Profilim > Şifreyi değiştir alan kuralları ("sen" dili). Şifre kuralları PasswordRules'ta ortak.
public class RequestPasswordChangeCodeCommandValidator : AbstractValidator<RequestPasswordChangeCodeCommand>
{
    public RequestPasswordChangeCodeCommandValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty().WithMessage("Mevcut şifreni yaz.");
    }
}

public class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Telefonuna gelen kodu yaz.")
            .Matches(@"^\d{6}$").WithMessage("Kod 6 haneli olmalı.");
        RuleFor(x => x.NewPassword).StrongPassword();
        RuleFor(x => x.ConfirmPassword)
            .Equal(x => x.NewPassword).WithMessage("Şifreler birbiriyle aynı değil.");
    }
}