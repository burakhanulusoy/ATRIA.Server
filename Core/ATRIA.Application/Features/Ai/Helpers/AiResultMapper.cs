using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Results;
using ATRIA.Domain.Entities;

namespace ATRIA.Application.Features.Ai.Helpers;

public static class AiResultMapper
{
    public static AiModelResult ToResult(AiJobModels models, IReadOnlyList<AiPricedModel> knownModels)
    {
        bool canHaveFallback = AiModelDefaults.CanHaveFallback(models.Job);

        return new AiModelResult(
            models.Job,
            AiTexts.JobName(models.Job),
            AiTexts.JobDescription(models.Job),
            models.Main.Name,
            models.Main.Price.Input,
            models.Main.Price.Output,
            AiTexts.PriceUnit(models.Job),
            models.Since,
            models.Fallback?.Name,
            canHaveFallback,
            canHaveFallback ? knownModels.Select(m => m.Name).ToList() : [],
            models.PreviousModel);
    }
    public static AiLimitsResult ToResult(AiLimitSettings limits)
    {
        return new AiLimitsResult(
            limits.TrialLimitUsd,
            limits.StarterLimitUsd,
            limits.StandardLimitUsd,
            limits.EnterpriseLimitUsd,
            limits.TotalLimitUsd,
            limits.DailyQuestionLimit,
            limits.AllPausedAt);
    }

    public static AiApiKeyResult ToResult(AiApiKey key, decimal totalCostUsd)
    {
        return new AiApiKeyResult(key.Id, key.Name, key.LastFour, key.AddedByName, key.CreatedAt, key.RetiredAt, totalCostUsd);
    }
}