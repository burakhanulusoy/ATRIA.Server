using ATRIA.Application.Features.People.Commands;
using ATRIA.Application.Features.People.Helpers;
using FluentValidation;

namespace ATRIA.Application.Features.People.Validators;

// Kişisel bilgilerin ORTAK kuralları. abstract: tek başına kullanılmaz, Create ve Update validator'ları bundan türer.
// AddValidatorsFromAssembly abstract sınıfları kaydetmez, sadece türeyenleri kaydeder.
//
// Taslak mantığı: Ad, soyad ve e-posta ZORUNLU. Diğerleri boş olabilir ama doluysa geçerli olmalı
// (.When(...) = "sadece bu şart sağlanıyorsa kontrol et").
public abstract class PersonalInfoValidator<T> : AbstractValidator<T> where T : IPersonalInfoCommand
{
    // Türkiye'de çalışma yaşı alt sınırı 15 (4857 sayılı İş Kanunu).
    private const int MinimumWorkingAge = 15;
    private const int MaximumAge = 100;

    protected PersonalInfoValidator()
    {
        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("Ad zorunludur.")
            .MaximumLength(50).WithMessage("Ad en fazla 50 karakter olabilir.");

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage("Soyad zorunludur.")
            .MaximumLength(50).WithMessage("Soyad en fazla 50 karakter olabilir.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("İş e-postası zorunludur.")
            .EmailAddress().WithMessage("Geçerli bir e-posta adresi girin.")
            .MaximumLength(256).WithMessage("E-posta en fazla 256 karakter olabilir.");

        // Cep telefonu: +90 ve 5 ile başlayan 10 hane (+905321234567)
        RuleFor(x => x.PhoneNumber)
            .Matches(@"^\+905\d{9}$").WithMessage("Cep telefonu 5 ile başlayan 10 haneli olmalıdır.")
            .When(x => !string.IsNullOrWhiteSpace(x.PhoneNumber));

        RuleFor(x => x.NationalId)
            .Must(NationalIdChecker.IsValid).WithMessage("T.C. kimlik numarası geçerli değil.")
            .When(x => !string.IsNullOrWhiteSpace(x.NationalId));

        RuleFor(x => x.BirthDate)
            .Must(BeValidBirthDate).WithMessage($"Doğum tarihi geçerli değil. Kişi en az {MinimumWorkingAge} yaşında olmalıdır.")
            .When(x => x.BirthDate.HasValue);

        RuleFor(x => x.Address)
            .MaximumLength(500).WithMessage("Adres en fazla 500 karakter olabilir.");

        RuleFor(x => x.EmergencyContactName)
            .MaximumLength(100).WithMessage("Acil durum kişisinin adı en fazla 100 karakter olabilir.");

        // IsInEnum: listede olmayan bir sayı (örneğin 99) gönderilirse yakalar
        RuleFor(x => x.EmergencyContactRelation)
            .IsInEnum().WithMessage("Yakınlık derecesi geçerli değil.")
            .When(x => x.EmergencyContactRelation.HasValue);

        // Acil durum telefonu sabit hat da olabilir: +90 ve 10 hane
        RuleFor(x => x.EmergencyContactPhone)
            .Matches(@"^\+90\d{10}$").WithMessage("Acil durum telefonu 10 haneli olmalıdır.")
            .When(x => !string.IsNullOrWhiteSpace(x.EmergencyContactPhone));
    }

    // Doğum tarihi: en az 15 yıl önce, en fazla 100 yıl önce
    private static bool BeValidBirthDate(DateOnly? birthDate)
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.UtcNow);
        DateOnly latestAllowed = today.AddYears(-MinimumWorkingAge);
        DateOnly earliestAllowed = today.AddYears(-MaximumAge);

        return birthDate <= latestAllowed && birthDate >= earliestAllowed;
    }
}