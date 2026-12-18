using ATRIA.Application.Features.Auth.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.Auth.Validators;

// Tasarımdaki şifre kuralları, Türkçe mesajlarla.
// Identity de aynı kuralları kontrol ediyor (ServiceRegistration'daki Password ayarları) ama mesajları İngilizce;
// kullanıcı önce buradaki Türkçe mesajları görür. "Geçici şifreden farklı" kuralı handler'da.
public class SetInitialPasswordCommandValidator : AbstractValidator<SetInitialPasswordCommand>
{
    public SetInitialPasswordCommandValidator()
    {
        // Kurallar PasswordRules'ta (Şifremi unuttum ve Şifreyi değiştir de aynısını kullanır)
        RuleFor(x => x.NewPassword).StrongPassword();

        RuleFor(x => x.ConfirmPassword)
            .Equal(x => x.NewPassword).WithMessage("Şifreler birbiriyle aynı değil.");
    }
}