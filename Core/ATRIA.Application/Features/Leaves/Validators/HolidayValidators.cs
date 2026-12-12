using ATRIA.Application.Features.Leaves.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.Leaves.Validators;

public class CreateHolidayValidator : AbstractValidator<CreateHolidayCommand>
{
    public CreateHolidayValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Tatilin adını yazın.")
            .MaximumLength(100).WithMessage("Tatil adı en fazla 100 karakter olabilir.");

        RuleFor(x => x.Date.Year)
            .InclusiveBetween(2000, 2100).WithMessage("Geçerli bir tarih seçin.");
    }
}

public class UpdateHolidayValidator : AbstractValidator<UpdateHolidayCommand>
{
    public UpdateHolidayValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Tatilin adını yazın.")
            .MaximumLength(100).WithMessage("Tatil adı en fazla 100 karakter olabilir.");

        RuleFor(x => x.Date.Year)
            .InclusiveBetween(2000, 2100).WithMessage("Geçerli bir tarih seçin.");
    }
}