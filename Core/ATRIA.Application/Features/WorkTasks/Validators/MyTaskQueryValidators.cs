using ATRIA.Application.Features.WorkTasks.Queries;
using FluentValidation;

namespace ATRIA.Application.Features.WorkTasks.Validators;

public class GetMyTasksValidator : AbstractValidator<GetMyTasksQuery>
{
    public GetMyTasksValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1).When(x => x.Page.HasValue).WithMessage("Sayfa numarası 1 ya da daha büyük olmalı.");

        RuleFor(x => x.Filter)
            .IsInEnum().When(x => x.Filter.HasValue).WithMessage("Filtre geçersiz.");
    }
}

public class GetMyTaskCalendarValidator : AbstractValidator<GetMyTaskCalendarQuery>
{
    public GetMyTaskCalendarValidator()
    {
        RuleFor(x => x.Year).InclusiveBetween(2000, 2100).WithMessage("Yıl geçersiz.");
        RuleFor(x => x.Month).InclusiveBetween(1, 12).WithMessage("Ay 1 ile 12 arasında olmalı.");
    }
}


public class GetTeamTasksValidator : AbstractValidator<GetTeamTasksQuery>
{
    public GetTeamTasksValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1).When(x => x.Page.HasValue).WithMessage("Sayfa numarası 1 ya da daha büyük olmalı.");

        RuleFor(x => x.Filter)
            .IsInEnum().When(x => x.Filter.HasValue).WithMessage("Filtre geçersiz.");
    }
}