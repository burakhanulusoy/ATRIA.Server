using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Queries;
using FluentValidation;

namespace ATRIA.Application.Features.Ai.Validators;

public abstract class AiCostMonthValidator<T> : AbstractValidator<T> where T : IAiCostMonth
{
    private static readonly DateOnly FirstAllowed = new(2026, 1, 1);

    protected AiCostMonthValidator()
    {
        RuleFor(x => x.Month)
            .Must(month => month is null || (month >= FirstAllowed && month < AiMonth.Current().AddMonths(1)))
            .WithMessage("Bu ay ya da geçmiş bir ay seçin.");
    }
}

public class GetAiCostsQueryValidator : AiCostMonthValidator<GetAiCostsQuery>
{
}

public class GetAiCompanyCostQueryValidator : AiCostMonthValidator<GetAiCompanyCostQuery>
{
}

public class ExportAiCostsQueryValidator : AiCostMonthValidator<ExportAiCostsQuery>
{
}