using ATRIA.Application.Features.Ai.Models;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Ai.Helpers;

// Kurulumdaki modeller ve OpenAI'ın 23 Aralık 2026 fiyatları. Panelden değiştirilen iş artık buraya bakmaz.
// Sesin yedeği yok: OpenAI'ın diğer dosya çevirme modellerinin hepsi 26 Şubat 2027'de kapanıyor.
public static class AiModelDefaults
{
    private static readonly AiPricedModel Transcribe = new("gpt-transcribe", new AiPrice(0.0045m, null));
    private static readonly AiPricedModel Sol = new("gpt-6.2-sol", new AiPrice(2.00m, 10.00m));
    private static readonly AiPricedModel Luna = new("gpt-6-luna", new AiPrice(0.10m, 0.50m));
    private static readonly AiPricedModel Embedding = new("text-embedding-3-small", new AiPrice(0.02m, null));

    public static readonly IReadOnlyList<AiJob> Jobs = [AiJob.Transcription, AiJob.Summary, AiJob.Assistant, AiJob.Search];

    public static AiPricedModel MainFor(AiJob job)
    {
        switch (job)
        {
            case AiJob.Transcription: return Transcribe;
            case AiJob.Summary: return Sol;
            case AiJob.Assistant: return Luna;
            case AiJob.Search: return Embedding;
            default: throw new ArgumentOutOfRangeException(nameof(job), job, null);
        }
    }

    public static AiPricedModel? FallbackFor(AiJob job)
    {
        switch (job)
        {
            case AiJob.Summary: return Luna;
            case AiJob.Assistant: return Sol;
            default: return null;
        }
    }

    public static bool HasOutputPrice(AiJob job)
    {
        return job is AiJob.Summary or AiJob.Assistant;
    }

    // Arama sayıları modelden modele farklıdır, karıştırılamaz: aramanın yedeği olmaz
    public static bool CanHaveFallback(AiJob job)
    {
        return job != AiJob.Search;
    }

    // Özet ve soru modelleri birbirinin yerine geçebilir; ses ve arama modelleri geçemez
    public static bool AreInterchangeable(AiJob first, AiJob second)
    {
        return first == second || (HasOutputPrice(first) && HasOutputPrice(second));
    }
}