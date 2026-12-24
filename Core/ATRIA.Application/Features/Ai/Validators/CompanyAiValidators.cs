using ATRIA.Application.Features.Ai.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.Ai.Validators;

public class ChangeCompanyAiStateCommandValidator : AbstractValidator<ChangeCompanyAiStateCommand>
{
    public ChangeCompanyAiStateCommandValidator()
    {
        RuleFor(x => x.Action).IsInEnum().WithMessage("Geçerli bir işlem seçin.");
    }
}

public class SetCompanyAiLimitCommandValidator : AbstractValidator<SetCompanyAiLimitCommand>
{
    public SetCompanyAiLimitCommandValidator()
    {
        RuleFor(x => x.MonthlyLimitUsd!.Value).LimitRange()
            .OverridePropertyName(nameof(SetCompanyAiLimitCommand.MonthlyLimitUsd))
            .When(x => x.MonthlyLimitUsd is not null);
    }
}

public class SetCompanyDailyQuestionsCommandValidator : AbstractValidator<SetCompanyDailyQuestionsCommand>
{
    public SetCompanyDailyQuestionsCommandValidator()
    {
        RuleFor(x => x.DailyQuestionLimit!.Value).DailyQuestionRange()
            .OverridePropertyName(nameof(SetCompanyDailyQuestionsCommand.DailyQuestionLimit))
            .When(x => x.DailyQuestionLimit is not null);
    }
}

public class GrantAiExtraCommandValidator : AbstractValidator<GrantAiExtraCommand>
{
    public GrantAiExtraCommandValidator()
    {
        RuleFor(x => x.AmountUsd)
            .GreaterThanOrEqualTo(1).WithMessage("Ek hak en az 1 dolar olmalı.")
            .LessThanOrEqualTo(1000).WithMessage("Ek hak en fazla 1.000 dolar olabilir.");
    }
}

public class UpdateAiLimitsCommandValidator : AbstractValidator<UpdateAiLimitsCommand>
{
    public UpdateAiLimitsCommandValidator()
    {
        RuleFor(x => x.TrialLimitUsd).LimitRange();
        RuleFor(x => x.StarterLimitUsd).LimitRange();
        RuleFor(x => x.StandardLimitUsd).LimitRange();
        RuleFor(x => x.EnterpriseLimitUsd).LimitRange();
        RuleFor(x => x.TotalLimitUsd).LimitRange();
        RuleFor(x => x.DailyQuestionLimit).DailyQuestionRange();
    }
}

public class PauseAllAiCommandValidator : AbstractValidator<PauseAllAiCommand>
{
    public PauseAllAiCommandValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty().WithMessage("Şifrenizi yazın.");
    }
}

public class RequestAiExtraCommandValidator : AbstractValidator<RequestAiExtraCommand>
{
    public RequestAiExtraCommandValidator()
    {
        RuleFor(x => x.Note).MaximumLength(500).WithMessage("Not en fazla 500 karakter olabilir.");
    }
}

public static class CompanyAiValidationRules
{
    public static IRuleBuilderOptions<T, decimal> LimitRange<T>(this IRuleBuilder<T, decimal> rule)
    {
        return rule
            .GreaterThanOrEqualTo(1).WithMessage("Aylık sınır en az 1 dolar olmalı.")
            .LessThanOrEqualTo(10000).WithMessage("Aylık sınır en fazla 10.000 dolar olabilir.");
    }

    public static IRuleBuilderOptions<T, int> DailyQuestionRange<T>(this IRuleBuilder<T, int> rule)
    {
        return rule.InclusiveBetween(1, 500).WithMessage("Günlük soru sayısı 1 ile 500 arasında olmalı.");
    }
}