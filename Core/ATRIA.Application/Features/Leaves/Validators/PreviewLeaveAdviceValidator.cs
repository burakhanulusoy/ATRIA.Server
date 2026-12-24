using ATRIA.Application.Features.Leaves.Queries;
using FluentValidation;

namespace ATRIA.Application.Features.Leaves.Validators;

public class PreviewLeaveAdviceValidator : AbstractValidator<PreviewLeaveAdviceQuery>
{
    public PreviewLeaveAdviceValidator()
    {
        RuleFor(x => x.EndDate)
            .GreaterThanOrEqualTo(x => x.StartDate).WithMessage("Bitiş tarihi başlangıçtan önce olamaz.");

        RuleFor(x => x)
            .Must(x => x.EndDate.DayNumber - x.StartDate.DayNumber < 366)
            .WithMessage("Bir izin talebi en fazla 1 yıl olabilir.");
    }
}