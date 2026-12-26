using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace ATRIA.Application.Features.Ai.Services;

// Atria'nın özelliklerinin (not alma, özet, asistan, arama) yapay zekâya ulaştığı TEK yer.
// Doğru anahtarı ve modeli seçer, ana model cevap vermezse yedeğe geçer, masrafı yazar, sorunda uygulama sahibine haber verir.
// Hata fırlatmaz: AiAnswer.Failure ne olduğunu söyler.
public class AiClient(
    IAiProvider provider,
    AiConfiguration configuration,
    AiUsageWriter usageWriter,
    AiStatusMonitor status,
    AiOwnerNotifier notifier,
    CompanyAiAccess companyAccess,
    ILogger<AiClient> logger)
{
    // companyId: masrafı kimin (boş: uygulama sahibinin denemesi). Şirkette yapay zekâ kapalıysa ya da hakkı dolduysa istek gitmez.
    // finishStartedWork: süren toplantının konuşması. Hak dolsa da gider; yapay zekânın açık olduğunu MeetingAudioGate kontrol eder.
    public async Task<AiAnswer<AiTranscript>> TranscribeAsync(
        Guid? companyId, AiTranscriptionRequest request, bool finishStartedWork = false, CancellationToken cancellationToken = default)
    {
        return await CallAsync(AiJob.Transcription, companyId, finishStartedWork,
            (key, model) => provider.TranscribeAsync(key, model, request, cancellationToken));
    }

    // Cevap T'ye çevrilir; şema T'nin alanlarıyla aynı olmalı (camelCase).
    // finishStartedWork: başlamış işin sonu (süren toplantının özeti). Hak dolsa ya da yapay zekâ durdurulsa da çıkar.
    public async Task<AiAnswer<T>> GenerateAsync<T>(
        AiJob job, Guid? companyId, AiGenerationRequest request, bool finishStartedWork = false, CancellationToken cancellationToken = default)
        where T : class
    {
        AiAnswer<string> answer = await CallAsync(job, companyId, finishStartedWork,
            (key, model) => provider.GenerateAsync(key, model, request, cancellationToken));

        if (!answer.Succeeded)
        {
            return new AiAnswer<T>(null, answer.Failure);
        }

        try
        {
            T? value = JsonSerializer.Deserialize<T>(answer.Value!, JsonSerializerOptions.Web);
            return value is null ? new AiAnswer<T>(null, AiFailureKind.UnreadableAnswer) : new AiAnswer<T>(value, null);
        }
        catch (JsonException exception)
        {
            // Mesaj yazılmaz: içinde cevabın bir parçası olabilir
            logger.LogWarning("Yapay zekâ cevabı beklenen biçimde değil ({Schema}, satır {Line}).", request.SchemaName, exception.LineNumber);
            return new AiAnswer<T>(null, AiFailureKind.UnreadableAnswer);
        }
    }

    public async Task<AiAnswer<IReadOnlyList<float[]>>> EmbedAsync(Guid? companyId, IReadOnlyList<string> texts, CancellationToken cancellationToken = default)
    {
        return await CallAsync(AiJob.Search, companyId, finishStartedWork: false,
            (key, model) => provider.EmbedAsync(key, model, texts, cancellationToken));
    }

    private async Task<AiAnswer<T>> CallAsync<T>(AiJob job, Guid? companyId, bool finishStartedWork, Func<string, string, Task<AiReply<T>>> call)
    {
        if (companyId is Guid id && !finishStartedWork && await FindBlockAsync(id) is AiFailureKind block)
        {
            return new AiAnswer<T>(default, block);
        }

        AiKey? key = await configuration.GetKeyAsync();
        if (key is null)
        {
            return new AiAnswer<T>(default, AiFailureKind.NoKey);
        }

        AiJobModels models = await configuration.GetModelsAsync(job);
        AiPricedModel? fallback = models.Fallback;
        bool skipMain = fallback is not null && await status.ShouldSkipMainAsync(job, DateTime.UtcNow);

        if (!skipMain)
        {
            (AiReply<T>? reply, AiFailureKind failure) = await TryAsync(call, key, models.Main);
            if (reply is not null)
            {
                await usageWriter.WriteAsync(job, companyId, key, models.Main, isFallback: false, reply.Usage);
                await status.RecordMainWorkedAsync(job, DateTime.UtcNow);
                return new AiAnswer<T>(reply.Value, null);
            }

            // Yanlış anahtar ve biten bakiye yedek modelde de aynıdır
            if (fallback is null || failure is AiFailureKind.InvalidKey or AiFailureKind.NoBalance)
            {
                return await FailAsync<T>(job, models.Main, failure);
            }
        }

        (AiReply<T>? fallbackReply, AiFailureKind fallbackFailure) = await TryAsync(call, key, fallback!);
        if (fallbackReply is null)
        {
            return await FailAsync<T>(job, fallback!, fallbackFailure);
        }

        await usageWriter.WriteAsync(job, companyId, key, fallback!, isFallback: true, fallbackReply.Usage);
        await status.RecordFallbackWorkedAsync(job, mainFailed: !skipMain, DateTime.UtcNow);
        await notifier.NotifyFallbackAsync(job, models.Main.Name, fallback!.Name);

        return new AiAnswer<T>(fallbackReply.Value, null);
    }

    // Şirkette yapay zekâ çalışamıyorsa nedeni
    private async Task<AiFailureKind?> FindBlockAsync(Guid companyId)
    {
        CompanyAiState? state = await companyAccess.GetAsync(companyId);

        switch (state?.Status)
        {
            case CompanyAiStatus.Active: return null;
            case CompanyAiStatus.LimitReached: return AiFailureKind.LimitReached;
            default: return AiFailureKind.CompanyClosed;
        }
    }

    // Reply null ise Failure geçerlidir
    private static async Task<(AiReply<T>? Reply, AiFailureKind Failure)> TryAsync<T>(
        Func<string, string, Task<AiReply<T>>> call, AiKey key, AiPricedModel model)
    {
        try
        {
            return (await call(key.Value, model.Name), default);
        }
        catch (AiProviderException exception)
        {
            return (null, exception.Kind);
        }
    }

    private async Task<AiAnswer<T>> FailAsync<T>(AiJob job, AiPricedModel model, AiFailureKind failure)
    {
        await status.RecordFailureAsync(job, failure, DateTime.UtcNow);
        await notifier.NotifyFailureAsync(job, model.Name, failure);
        return new AiAnswer<T>(default, failure);
    }
}