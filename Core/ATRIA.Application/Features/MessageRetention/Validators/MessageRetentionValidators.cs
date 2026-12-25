using ATRIA.Application.Features.MessageRetention.Commands;
using ATRIA.Application.Features.MessageRetention.Queries;
using ATRIA.Domain.Constants;
using FluentValidation;

namespace ATRIA.Application.Features.MessageRetention.Validators;

public class ChangeMessageRetentionValidator : AbstractValidator<ChangeMessageRetentionCommand>
{
    public ChangeMessageRetentionValidator()
    {
        RuleFor(x => x.Years).MustBeRetentionYears();
    }
}

public class PreviewMessageRetentionValidator : AbstractValidator<PreviewMessageRetentionQuery>
{
    public PreviewMessageRetentionValidator()
    {
        RuleFor(x => x.Years).MustBeRetentionYears();
    }
}

internal static class MessageRetentionRules
{
    public static void MustBeRetentionYears<T>(this IRuleBuilder<T, int> rule)
    {
        rule.InclusiveBetween(MessageRetentionLimits.MinYears, MessageRetentionLimits.MaxYears)
            .WithMessage($"Saklama süresi en az {MessageRetentionLimits.MinYears}, en çok {MessageRetentionLimits.MaxYears} yıl olabilir.");
    }
}