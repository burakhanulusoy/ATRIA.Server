using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Domain.Enums;
using System.Collections.Concurrent;

namespace ATRIA.IntegrationTests.Setup;

// OpenAI'ın yerine geçer ve kendisine gelen yazıları saklar: "yapay zekâya ne gitti, gitti mi?" buradan görülür.
// Bu tür sahteye mühendislikte "spy" denir.
public sealed class SpyAiProvider : IAiProvider
{
    // Soruda bu ifade varsa ana model o istekte cevap vermez
    public const string BreaksMainModel = "[ana model bozuk]";

    // Asistan ilk istekte mesajın türünü sorar. "Thanks" cevabını kod yazar, ikinci bir istek gerekmez.
    private const string Answer = """{ "intent": "Thanks", "search": "", "question": "", "from": "", "to": "" }""";

    private static readonly AiUsage Usage = new(InputTokens: 1000, OutputTokens: 50, AudioSeconds: 0);

    private readonly ConcurrentQueue<string> receivedTexts = new();

    // false: gerçek servis gibi davranılır, masraf da yazılır
    public bool IsTestMode { get { return false; } }

    public Task<AiReply<string>> GenerateAsync(
        string apiKey, string model, AiGenerationRequest request, CancellationToken cancellationToken = default)
    {

        if (request.Content.Contains(BreaksMainModel) && model == AiModelDefaults.MainFor(AiJob.Assistant).Name)
        {
            throw new AiProviderException(AiFailureKind.Busy);
        }

        receivedTexts.Enqueue(request.Content);
        return Task.FromResult(new AiReply<string>(Answer, Usage));
    }

    // İçinde bu ifade geçen, yapay zekâya gitmiş yazı; gitmediyse null
    public string? FindReceivedText(string phrase)
    {
        return receivedTexts.FirstOrDefault(text => text.Contains(phrase));
    }

    // ---------- BU TESTLERDE KULLANILMAYANLAR ----------

    public Task CheckKeyAsync(string apiKey, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public Task<AiReply<AiTranscript>> TranscribeAsync(
        string apiKey, string model, AiTranscriptionRequest request, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public Task<AiReply<IReadOnlyList<float[]>>> EmbedAsync(
        string apiKey, string model, IReadOnlyList<string> texts, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }
}