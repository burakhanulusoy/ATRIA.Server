using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Domain.Enums;
using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json.Nodes;

namespace ATRIA.Infrastructure.Services.Ai;

// SADECE GELİŞTİRME (Ai:Provider "Fake"): OpenAI'a istek gitmez, hazır cevap döner, masraf olmaz.
// Hataları denemek için:
//   - Anahtarın içinde "yanlis" → anahtar geçersiz, "bakiyesiz" → bakiye yok, "izinsiz" → özet modeline izin yok
//   - Model adında "olmayan" → böyle bir model yok
//   - Break(model, hata): o model düzeltilene kadar hata verir (yedek modeli denemek için)
// Singleton: bozulan modelleri hatırlar.
public class FakeAiProvider : IAiProvider, IAiTestSwitch
{
    private const int EmbeddingSize = 64;
    private const int StemLength = 5;
    private static readonly TimeSpan AnswerDelay = TimeSpan.FromMilliseconds(200);

    private readonly ConcurrentDictionary<string, AiFailureKind> brokenModels = new();

    public bool IsTestMode
    {
        get { return true; }
    }

    public void Break(string model, AiFailureKind kind)
    {
        brokenModels[model] = kind;
    }

    public void Repair(string model)
    {
        brokenModels.TryRemove(model, out _);
    }

    public Task CheckKeyAsync(string apiKey, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public async Task<AiReply<AiTranscript>> TranscribeAsync(
     string apiKey, string model, AiTranscriptionRequest request, CancellationToken cancellationToken = default)
    {
        await AnswerAsync(apiKey, model, cancellationToken);
        var transcript = new AiTranscript("Test modunda hazır konuşma metni.", request.WithConfidence ? 0.95 : null);
        return new AiReply<AiTranscript>(transcript, new AiUsage(0, 0, WavAudio.ReadSeconds(request.Wav) ?? 0));
    }

    public async Task<AiReply<string>> GenerateAsync(
        string apiKey, string model, AiGenerationRequest request, CancellationToken cancellationToken = default)
    {
        await AnswerAsync(apiKey, model, cancellationToken);

        if (apiKey.Contains("izinsiz") && model == AiModelDefaults.MainFor(AiJob.Summary).Name)
        {
            throw new AiProviderException(AiFailureKind.NoPermission);
        }

        // Yaklaşık token: 4 karakter bir token
        long inputTokens = (request.Instructions.Length + request.Content.Length) / 4;
        return new AiReply<string>(CreateSample(request.Schema)?.ToJsonString() ?? "{}", new AiUsage(inputTokens, 50, 0));
    }

    public async Task<AiReply<IReadOnlyList<float[]>>> EmbedAsync(
        string apiKey, string model, IReadOnlyList<string> texts, CancellationToken cancellationToken = default)
    {
        await AnswerAsync(apiKey, model, cancellationToken);
        IReadOnlyList<float[]> vectors = texts.Select(CountWords).ToList();
        return new AiReply<IReadOnlyList<float[]>>(vectors, new AiUsage(texts.Sum(t => t.Length) / 4, 0, 0));
    }

    private async Task AnswerAsync(string apiKey, string model, CancellationToken cancellationToken)
    {
        await Task.Delay(AnswerDelay, cancellationToken);

        if (apiKey.Contains("yanlis"))
        {
            throw new AiProviderException(AiFailureKind.InvalidKey);
        }

        if (apiKey.Contains("bakiyesiz"))
        {
            throw new AiProviderException(AiFailureKind.NoBalance);
        }

        if (model.Contains("olmayan"))
        {
            throw new AiProviderException(AiFailureKind.ModelNotFound);
        }

        if (brokenModels.TryGetValue(model, out AiFailureKind kind))
        {
            throw new AiProviderException(kind);
        }
    }

    // Aynı kelimeleri içeren metinler birbirine yakın çıkar: arama test modunda da denenebilsin.
    // Türkçe ekler yanıltmasın diye kelimelerin sadece başına bakılır.
    private static float[] CountWords(string text)
    {
        var vector = new float[EmbeddingSize];

        foreach (string word in text.ToLower(CultureInfo.GetCultureInfo("tr-TR")).Split([' ', '.', ',', ':', '?', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            int slot = word.Take(StemLength).Aggregate(17, (hash, letter) => (hash * 31 + letter) % 10_007) % EmbeddingSize;
            vector[slot]++;
        }

        return vector;
    }

    // Şemaya uyan en basit cevap: metinler hazır yazı, sayılar 1, listeler tek öğeli
    private static JsonNode? CreateSample(JsonNode? schema)
    {
        JsonNode? type = schema?["type"];
        string? name = type is JsonArray types ? types[0]?.ToString() : type?.ToString();

        switch (name)
        {
            case "object":
                var result = new JsonObject();
                foreach (var property in schema!["properties"]!.AsObject())
                {
                    result[property.Key] = CreateSample(property.Value);
                }

                return result;
            case "array": return new JsonArray(CreateSample(schema!["items"]));
            case "boolean": return false;
            case "integer" or "number": return 1;
            case "string": return schema!["enum"] is JsonArray values ? values[0]!.DeepClone() : "Test modunda hazır cevap.";
            default: return null;
        }
    }
}