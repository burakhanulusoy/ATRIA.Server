using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Ai.Commands;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Results;
using ATRIA.Application.Features.Ai.Services;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.Ai.Handlers;

// Model penceresindeki "Dene": süre, tutar ve örnek sonuç. Hiçbir şey değiştirmez.
public class TestAiModelHandler(AiConfiguration configuration, AiModelTester tester)
    : IRequestHandler<TestAiModelCommand, BaseResult<AiModelTestResult>>
{
    public async Task<BaseResult<AiModelTestResult>> Handle(TestAiModelCommand request, CancellationToken cancellationToken)
    {
        AiKey? key = await configuration.GetKeyAsync();
        if (key is null)
        {
            return BaseResult<AiModelTestResult>.Fail(AiTexts.ForFailure(AiFailureKind.NoKey, null));
        }

        var price = new AiPrice(request.InputPrice, AiModelDefaults.HasOutputPrice(request.Job) ? request.OutputPrice : null);
        (AiModelTestResult result, _) = await tester.TestAsync(
            key, request.Job, new AiPricedModel(request.Model.Trim(), price), cancellationToken);

        return result.Succeeded
            ? BaseResult<AiModelTestResult>.Success(result)
            : BaseResult<AiModelTestResult>.Fail(nameof(request.Model), result.Error!);
    }
}

// "Bu modele geç"
public class ChangeAiModelHandler(AiConfiguration configuration, AiModelSwitcher switcher)
    : IRequestHandler<ChangeAiModelCommand, BaseResult<AiModelResult>>
{
    public async Task<BaseResult<AiModelResult>> Handle(ChangeAiModelCommand request, CancellationToken cancellationToken)
    {
        string model = request.Model.Trim();
        string? fallbackName = string.IsNullOrWhiteSpace(request.FallbackModel) ? null : request.FallbackModel.Trim();
        AiPricedModel? fallback = null;

        if (fallbackName is not null)
        {
            if (!AiModelDefaults.CanHaveFallback(request.Job))
            {
                return BaseResult<AiModelResult>.Fail(nameof(request.FallbackModel), AiTexts.FallbackNotAllowed);
            }

            if (fallbackName == model)
            {
                return BaseResult<AiModelResult>.Fail(nameof(request.FallbackModel), AiTexts.SameFallback);
            }

            // Ekranda yedeğin fiyatı sorulmaz: fiyatı daha önce yazılmış modellerden seçilir
            IReadOnlyList<AiPricedModel> known = await configuration.GetKnownModelsAsync(request.Job);
            fallback = known.FirstOrDefault(m => m.Name == fallbackName);
            if (fallback is null)
            {
                return BaseResult<AiModelResult>.Fail(nameof(request.FallbackModel), AiTexts.UnknownFallback);
            }
        }

        var price = new AiPrice(request.InputPrice, AiModelDefaults.HasOutputPrice(request.Job) ? request.OutputPrice : null);
        return await switcher.SwitchAsync(request.Job, new AiPricedModel(model, price), fallback, cancellationToken);
    }
}

// "Önceki modele dön"
public class RevertAiModelHandler(AiConfiguration configuration, AiModelSwitcher switcher)
    : IRequestHandler<RevertAiModelCommand, BaseResult<AiModelResult>>
{
    public async Task<BaseResult<AiModelResult>> Handle(RevertAiModelCommand request, CancellationToken cancellationToken)
    {
        AiModelSetting? previous = await configuration.GetPreviousAsync(request.Job);
        if (previous is null)
        {
            return BaseResult<AiModelResult>.Fail(AiTexts.NoPreviousModel);
        }

        IReadOnlyList<AiPricedModel> known = await configuration.GetKnownModelsAsync(request.Job);
        AiPricedModel? fallback = known.FirstOrDefault(m => m.Name == previous.FallbackModel);
        var main = new AiPricedModel(previous.Model, new AiPrice(previous.InputPrice, previous.OutputPrice));

        return await switcher.SwitchAsync(request.Job, main, fallback, cancellationToken);
    }
}