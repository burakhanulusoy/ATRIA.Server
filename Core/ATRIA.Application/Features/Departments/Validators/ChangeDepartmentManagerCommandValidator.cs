using ATRIA.Application.Features.Departments.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.Departments.Validators;

// Sadece "boş mu?" kontrolleri. "Kişi bu departmanda mı, aktif mi?" kuralları handler'da,
// çünkü kişiyi ve departmanı yüklemek gerekiyor (kayıt durumuna bağlı kurallar handler'da demiştik).
public class ChangeDepartmentManagerCommandValidator : AbstractValidator<ChangeDepartmentManagerCommand>
{
    public ChangeDepartmentManagerCommandValidator()
    {
        RuleFor(x => x.DepartmentId)
            .NotEmpty().WithMessage("Departman seçilmedi.");

        RuleFor(x => x.ManagerId)
            .NotEmpty().WithMessage("Yönetici olacak kişi seçilmedi.");
    }
}