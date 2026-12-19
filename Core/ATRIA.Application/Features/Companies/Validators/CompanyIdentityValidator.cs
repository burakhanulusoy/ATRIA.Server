using ATRIA.Application.Features.Companies.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.Companies.Validators;

// Şirket kimliğinin kuralları TEK yerde. "Yeni şirket kur" ve "Şirketi düzenle" validator'ları Include ile kullanır.
// Hata alan adları komuttakilerle aynı kalır (Name, TaxNumber...).
public class CompanyIdentityValidator : AbstractValidator<ICompanyIdentity>
{
    public CompanyIdentityValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Şirket adı zorunludur.")
            .MaximumLength(200).WithMessage("Şirket adı en fazla 200 karakter olabilir.");

        RuleFor(x => x.Sector)
            .NotEmpty().WithMessage("Sektör zorunludur.")
            .MaximumLength(100).WithMessage("Sektör en fazla 100 karakter olabilir.");

        RuleFor(x => x.TaxOffice)
            .NotEmpty().WithMessage("Vergi dairesi zorunludur.")
            .MaximumLength(100).WithMessage("Vergi dairesi en fazla 100 karakter olabilir.");

        // Vergi no 10 hane; şahıs şirketinde T.C. kimlik no (11 hane)
        RuleFor(x => x.TaxNumber)
            .NotEmpty().WithMessage("Vergi no zorunludur.")
            .Matches(@"^\d{10,11}$").WithMessage("Vergi no 10 haneli (şahıs şirketinde T.C. kimlik no 11 haneli) olmalıdır.");

        // Şirket telefonu sabit hat da olabilir: +90 ve 10 hane
        RuleFor(x => x.Phone)
            .NotEmpty().WithMessage("Telefon zorunludur.")
            .Matches(@"^\+90\d{10}$").WithMessage("Telefon 10 haneli olmalıdır.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("E-posta zorunludur.")
            .EmailAddress().WithMessage("Geçerli bir e-posta adresi girin.")
            .MaximumLength(256).WithMessage("E-posta en fazla 256 karakter olabilir.");

        RuleFor(x => x.Address)
            .NotEmpty().WithMessage("Adres zorunludur.")
            .MaximumLength(500).WithMessage("Adres en fazla 500 karakter olabilir.");
    }
}