using ATRIA.Application.Features.Departments.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.Departments.Validators;

// Güncellemenin İSTEKLE ilgili kuralları. "Kapasite kişi sayısının altına düşemez" kuralı burada değil,
// handler'da; çünkü onun için departmanı kişileriyle birlikte yüklemek gerekiyor.
public class UpdateDepartmentCommandValidator : AbstractValidator<UpdateDepartmentCommand>
{
    public UpdateDepartmentCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Departman seçilmedi.");   // Guid için NotEmpty: 0000... olamaz

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Departman adı boş olamaz.")
            .MaximumLength(100).WithMessage("Departman adı en fazla 100 karakter olabilir.");

        RuleFor(x => x.Capacity)
            .GreaterThan(0).WithMessage("Kapasite en az 1 kişi olmalı.")
            .LessThanOrEqualTo(500).WithMessage("Kapasite en fazla 500 kişi olabilir.");
    }
}