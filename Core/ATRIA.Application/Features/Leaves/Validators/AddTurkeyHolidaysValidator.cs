using ATRIA.Application.Features.Leaves.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.Leaves.Validators;

public class AddTurkeyHolidaysValidator : AbstractValidator<AddTurkeyHolidaysCommand>
{
    public AddTurkeyHolidaysValidator()
    {
        RuleFor(x => x.Year)
            .InclusiveBetween(2000, 2100).WithMessage("Geçerli bir yıl seçin.");
    }
}