using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Queries;
using ATRIA.Application.Features.Ai.Results;
using ATRIA.Application.Features.Ai.Services;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.Ai.Handlers;

public class GetAiSettingsHandler(
    IRepository<AiApiKey> keyRepository,
    IAiUsageStore usageStore,
    AiConfiguration configuration,
    AiStatusMonitor status,
    CompanyAiAccess companyAccess,
    IAiProvider provider) : IRequestHandler<GetAiSettingsQuery, BaseResult<AiSettingsResult>>
{
    public async Task<BaseResult<AiSettingsResult>> Handle(GetAiSettingsQuery request, CancellationToken cancellationToken)
    {
        List<AiApiKey> keys = await keyRepository.GetAllAsync();
        IReadOnlyDictionary<Guid, decimal> totals = await usageStore.GetTotalsByKeyAsync(cancellationToken);
        IReadOnlyList<AiJobModels> models = await configuration.GetModelsAsync();

        var modelResults = new List<AiModelResult>();
        foreach (AiJobModels model in models)
        {
            modelResults.Add(AiResultMapper.ToResult(model, await configuration.GetKnownModelsAsync(model.Job)));
        }

        // Kullanılan anahtar önce, sonra yeniden eskiye
        List<AiApiKeyResult> keyResults = keys
            .OrderBy(k => k.RetiredAt is not null)
            .ThenByDescending(k => k.CreatedAt)
            .Select(k => AiResultMapper.ToResult(k, totals.GetValueOrDefault(k.Id)))
            .ToList();

        AiStatusResult statusResult = AiStatusBuilder.Build(
           await status.GetSnapshotAsync(), models, keys.Any(k => k.RetiredAt is null), provider.IsTestMode);

        AiLimitsResult limits = AiResultMapper.ToResult(await companyAccess.GetLimitsAsync());
        return BaseResult<AiSettingsResult>.Success(new AiSettingsResult(statusResult, keyResults, modelResults, limits));
    }
}