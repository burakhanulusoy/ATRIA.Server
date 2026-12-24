using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Results;
using ATRIA.Domain.Enums;
using System.Diagnostics;
using System.Text.Json.Nodes;

namespace ATRIA.Application.Features.Ai.Services;

// Panelden yapılan denemeler: anahtar ekleme, model değiştirme, "Bağlantıyı dene".
// Hazır bir örnek toplantıyla çalışır, şirket verisi kullanılmaz. Masrafı şirketsiz satır olarak yazılır.
public class AiModelTester(IAiProvider provider, AiUsageWriter usageWriter)
{
    private const string AnswerProperty = "answer";

    private const string SampleMeeting = """
        1 | 10:02 | Ayşe: Giriş ekranını bu hafta bitirelim.
        2 | 10:03 | Mert: Tamam, cuma akşamına kadar bitiririm.
        3 | 10:04 | Ayşe: Teslim tarihi de 15 Ocak olsun, herkes uygun mu?
        4 | 10:04 | Mert: Uygun.
        5 | 10:05 | Zeynep: Bildirim sesine ne yapacağız?
        6 | 10:06 | Ayşe: Onu haftaya konuşalım.
        """;

    // Yanındaki failure: durumu güncellemek isteyen (bağlantı denemesi) kullanır
    public async Task<(AiModelTestResult Result, AiFailureKind? Failure)> TestAsync(
        AiKey key, AiJob job, AiPricedModel model, CancellationToken cancellationToken)
    {
        var watch = Stopwatch.StartNew();
        try
        {
            AiReply<string> reply = await RunSampleAsync(key, job, model.Name, cancellationToken);
            watch.Stop();
            decimal cost = await usageWriter.WriteAsync(job, null, key, model, isFallback: false, reply.Usage);

            return (new AiModelTestResult(job, AiTexts.JobName(job), model.Name, true, null, (int)watch.ElapsedMilliseconds, cost, reply.Value), null);
        }
        catch (AiProviderException exception)
        {
            string error = AiTexts.ForFailure(exception.Kind, model.Name);
            return (new AiModelTestResult(job, AiTexts.JobName(job), model.Name, false, error, (int)watch.ElapsedMilliseconds, 0, null), exception.Kind);
        }
    }

    // Dört işin de şu anki ana modeli, aynı anda
    public async Task<IReadOnlyList<(AiModelTestResult Result, AiFailureKind? Failure)>> TestAllAsync(
        AiKey key, IReadOnlyList<AiJobModels> models, CancellationToken cancellationToken)
    {
        return await Task.WhenAll(models.Select(m => TestAsync(key, m.Job, m.Main, cancellationToken)));
    }

    private async Task<AiReply<string>> RunSampleAsync(AiKey key, AiJob job, string model, CancellationToken cancellationToken)
    {
        switch (job)
        {
            case AiJob.Transcription:
                AiReply<AiTranscript> transcript = await provider.TranscribeAsync(
                    key.Value, model, new AiTranscriptionRequest(WavAudio.CreateSilence(), "Deneme", []), cancellationToken);
                return new AiReply<string>("Bir saniyelik sessiz kayıt gönderildi, model cevap verdi.", transcript.Usage);

            case AiJob.Search:
                AiReply<IReadOnlyList<float[]>> vectors = await provider.EmbedAsync(key.Value, model, ["Teslim tarihi ne zaman?"], cancellationToken);
                return new AiReply<string>("Örnek soru arama için işlendi.", vectors.Usage);

            case AiJob.Summary:
                return await AskAsync(key, model, "Aşağıdaki toplantının en fazla 3 kısa cümlelik Türkçe özetini yaz. Sadece konuşulanları yaz.",
                    SampleMeeting, cancellationToken);

            default:
                return await AskAsync(key, model, "Soruyu sadece aşağıdaki toplantıya dayanarak, tek kısa Türkçe cümleyle cevapla.",
                    $"Soru: Teslim tarihi ne zaman?\n\n{SampleMeeting}", cancellationToken);
        }
    }

    private async Task<AiReply<string>> AskAsync(AiKey key, string model, string instructions, string content, CancellationToken cancellationToken)
    {
        var schema = new JsonObject
        {
            ["type"] = "object",
            ["additionalProperties"] = false,
            ["required"] = new JsonArray(AnswerProperty),
            ["properties"] = new JsonObject { [AnswerProperty] = new JsonObject { ["type"] = "string" } }
        };

        AiReply<string> reply = await provider.GenerateAsync(
            key.Value, model, new AiGenerationRequest(instructions, content, "sample", schema), cancellationToken);

        return reply with { Value = ReadAnswer(reply.Value) };
    }

    private static string ReadAnswer(string json)
    {
        try
        {
            string? answer = JsonNode.Parse(json)?[AnswerProperty]?.GetValue<string>();
            return answer ?? throw new AiProviderException(AiFailureKind.UnreadableAnswer);
        }
        catch (Exception exception) when (exception is System.Text.Json.JsonException or InvalidOperationException)
        {
            throw new AiProviderException(AiFailureKind.UnreadableAnswer);
        }
    }
}