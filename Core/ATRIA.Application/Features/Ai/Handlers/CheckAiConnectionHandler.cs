using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Ai.Commands;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Results;
using ATRIA.Application.Features.Ai.Services;
using MediatR;

namespace ATRIA.Application.Features.Ai.Handlers;

// "Bağlantıyı dene": dört ana model hazır örnekle çalıştırılır, üstteki bant sonuca göre yenilenir.
// E-posta gitmez: sonucu zaten ekranda.
public class CheckAiConnectionHandler(
    AiConfiguration configuration,
    AiModelTester tester,
    AiStatusMonitor status,
    IAiProvider provider) : IRequestHandler<CheckAiConnectionCommand, BaseResult<AiConnectionCheckResult>>
{
    public async Task<BaseResult<AiConnectionCheckResult>> Handle(CheckAiConnectionCommand request, CancellationToken cancellationToken)
    {
        AiKey? key = await configuration.GetKeyAsync();
        if (key is null)
        {
            return BaseResult<AiConnectionCheckResult>.Fail(AiTexts.ForFailure(AiFailureKind.NoKey, null));
        }

        IReadOnlyList<AiJobModels> models = await configuration.GetModelsAsync();
        var tests = await tester.TestAllAsync(key, models, cancellationToken);
        DateTime now = DateTime.UtcNow;

        // Önce çalışanlar: çalışan iş bağlantı sorununu siler, ardından gelen hata yeniden yazar
        foreach (var test in tests.OrderBy(t => t.Failure is not null))
        {
            if (test.Failure is AiFailureKind failure)
            {
                await status.RecordFailureAsync(test.Result.Job, failure, now);
            }
            else
            {
                await status.RecordMainWorkedAsync(test.Result.Job, now);
            }
        }

        AiStatusResult statusResult = AiStatusBuilder.Build(await status.GetSnapshotAsync(), models, hasKey: true, provider.IsTestMode);
        return BaseResult<AiConnectionCheckResult>.Success(
            new AiConnectionCheckResult(statusResult, tests.Select(t => t.Result).ToList()));
    }
}