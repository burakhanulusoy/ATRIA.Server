using ATRIA.Application.Features.Leaves.Queries;
using FluentValidation;

namespace ATRIA.Application.Features.Leaves.Validators;

// İki takvim de aynı kuralı kullanır: geçerli bir yıl ve ay
public class GetLeaveCalendarValidator : AbstractValidator<GetLeaveCalendarQuery>
{
    public GetLeaveCalendarValidator()
    {
        RuleFor(x => x.Year).InclusiveBetween(2000, 2100).WithMessage("Yıl geçersiz.");
        RuleFor(x => x.Month).InclusiveBetween(1, 12).WithMessage("Ay 1 ile 12 arasında olmalı.");
    }
}

public class GetMyLeaveCalendarValidator : AbstractValidator<GetMyLeaveCalendarQuery>
{
    public GetMyLeaveCalendarValidator()
    {
        RuleFor(x => x.Year).InclusiveBetween(2000, 2100).WithMessage("Yıl geçersiz.");
        RuleFor(x => x.Month).InclusiveBetween(1, 12).WithMessage("Ay 1 ile 12 arasında olmalı.");
    }
}