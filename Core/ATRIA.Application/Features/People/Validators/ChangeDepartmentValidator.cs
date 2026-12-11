using ATRIA.Application.Features.People.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.People.Validators;

public class ChangeDepartmentValidator : AbstractValidator<ChangeDepartmentCommand>
{
    public ChangeDepartmentValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("Kişi seçilmedi.");

        RuleFor(x => x.DepartmentId)
            .NotEmpty().WithMessage("Departman seçin.");
    }
}