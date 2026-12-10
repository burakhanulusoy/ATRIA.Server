using ATRIA.Application.Features.Auth.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.Auth.Validators;

// Sadece "boş mu?" kontrolleri. Şifrenin doğru olup olmadığı handler'ın işi.
// Şifre kurallarını (8 karakter, rakam...) burada KONTROL ETMİYORUZ: girişte kural değil doğruluk önemli;
// kurallar şifre belirlenirken kontrol edilir.
public class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.CompanyCode)
            .MaximumLength(20).WithMessage("Şirket kodu en fazla 20 karakter olabilir.");

        RuleFor(x => x.LoginName)
            .NotEmpty().WithMessage("Kullanıcı adı boş olamaz.")
            .MaximumLength(100).WithMessage("Kullanıcı adı en fazla 100 karakter olabilir.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Şifre boş olamaz.");
    }
}