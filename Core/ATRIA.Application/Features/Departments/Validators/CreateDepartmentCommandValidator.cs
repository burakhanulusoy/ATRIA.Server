using ATRIA.Application.Features.Departments.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.Departments.Validators;

public class CreateDepartmentValidator : AbstractValidator<CreateDepartmentCommand>
{
    public CreateDepartmentValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Departman adı zorunludur.")
            .MaximumLength(100).WithMessage("Departman adı en fazla 100 karakter olabilir.");

        RuleFor(x => x.Capacity)
            .InclusiveBetween(1, 500).WithMessage("Kapasite 1 ile 500 kişi arasında olmalıdır.");
    }
}