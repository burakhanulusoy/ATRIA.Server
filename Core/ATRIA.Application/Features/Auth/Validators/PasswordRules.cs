using FluentValidation;

namespace ATRIA.Application.Features.Auth.Validators;

// Şifre kuralları tek yerde: ilk şifre, Şifremi unuttum (P4) ve Şifreyi değiştir (P5) aynı kuralları kullanır.
// Identity de aynı kuralları kontrol ediyor (Persistence ServiceRegistration'daki Password ayarları) ama mesajları İngilizce;
// kullanıcı önce buradaki Türkçe mesajları görür.
public static class PasswordRules
{
    public const int MinimumLength = 8;

    public static IRuleBuilderOptions<T, string> StrongPassword<T>(this IRuleBuilder<T, string> rule)
    {
        return rule
            .NotEmpty().WithMessage("Yeni şifre boş olamaz.")
            .MinimumLength(MinimumLength).WithMessage($"Şifre en az {MinimumLength} karakter olmalı.")
            // char.IsUpper: Türkçe büyük harfleri de (Ş, Ğ, İ...) büyük harf sayar; Identity de aynı yöntemi kullanıyor.
            .Must(password => password.Any(char.IsUpper)).WithMessage("Şifrede en az bir büyük harf olmalı.")
            .Must(password => password.Any(char.IsLower)).WithMessage("Şifrede en az bir küçük harf olmalı.")
            .Must(password => password.Any(char.IsDigit)).WithMessage("Şifrede en az bir rakam olmalı.");
    }
}