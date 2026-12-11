using ATRIA.Application.Features.People.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.People.Validators;

// Ortak kurallar + güncellemeye özel: hangi kişi güncellenecek?
public class UpdatePersonalInfoValidator : PersonalInfoValidator<UpdatePersonalInfoCommand>
{
    public UpdatePersonalInfoValidator()
    {
        // base() (ortak kurallar) otomatik olarak önce çalışır, sonra bu kural eklenir.
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Kişi seçilmedi.");
    }
}