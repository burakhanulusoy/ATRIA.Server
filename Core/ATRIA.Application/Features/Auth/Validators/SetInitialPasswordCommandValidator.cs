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
        RuleFor(x => x.NewPassword)
            .NotEmpty().WithMessage("Yeni şifre boş olamaz.")
            .MinimumLength(8).WithMessage("Şifre en az 8 karakter olmalı.")
            // char.IsUpper: Türkçe büyük harfleri de (Ş, Ğ, İ...) büyük harf sayar; Identity de aynı yöntemi kullanıyor.
            .Must(password => password.Any(char.IsUpper)).WithMessage("Şifrede en az bir büyük harf olmalı.")
            .Must(password => password.Any(char.IsLower)).WithMessage("Şifrede en az bir küçük harf olmalı.")
            .Must(password => password.Any(char.IsDigit)).WithMessage("Şifrede en az bir rakam olmalı.");

        RuleFor(x => x.ConfirmPassword)
            .Equal(x => x.NewPassword).WithMessage("Şifreler birbiriyle aynı değil.");
    }
}