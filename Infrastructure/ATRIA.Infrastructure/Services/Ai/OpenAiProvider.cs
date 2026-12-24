using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Ai.Helpers;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ATRIA.Infrastructure.Services.Ai;

// OpenAI ile konuşan TEK yer. Anahtar, ses, konuşma metni ve cevap log'a YAZILMAZ.
public class OpenAiProvider(HttpClient httpClient, ILogger<OpenAiProvider> logger) : IAiProvider
{
    private const int MaxAttempts = 3;
    private const int MaxLoggedMessageLength = 300;
    private const int MaxHintLength = 100;
    private const int SearchVectorSize = 512;   // text-embedding-3 modelleri kısaltılmış vektör verebilir: arama hızlı, kayıt küçük

    public bool IsTestMode
    {
        get { return false; }
    }

    // Model listesini ister: ücretsiz. Tek deneme, Sistem durumunun süresi kısa.
    public async Task CheckKeyAsync(string apiKey, CancellationToken cancellationToken = default)
    {
        try
        {
            using JsonDocument response = await SendAsync(apiKey, "models", 1,
                () => new HttpRequestMessage(HttpMethod.Get, "v1/models"), cancellationToken);
        }
        catch (AiProviderException exception) when (exception.Kind == AiFailureKind.NoPermission)
        {
            // Kısıtlı anahtar model listesini göremeyebilir: anahtar yine de geçerlidir
        }
    }

    public async Task<AiReply<AiTranscript>> TranscribeAsync(
      string apiKey, string model, AiTranscriptionRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            return await SendAudioAsync(apiKey, model, request, cancellationToken);
        }
        catch (AiProviderException exception) when (request.WithConfidence && exception.Kind == AiFailureKind.Rejected)
        {
            // Panelden seçilen model güven bilgisini desteklemiyor olabilir: konuşma kaybolmasın, onsuz istenir
            return await SendAudioAsync(apiKey, model, request with { WithConfidence = false }, cancellationToken);
        }
    }

    private async Task<AiReply<AiTranscript>> SendAudioAsync(
        string apiKey, string model, AiTranscriptionRequest request, CancellationToken cancellationToken)
    {
        decimal seconds = WavAudio.ReadSeconds(request.Wav)
            ?? throw new ArgumentException("Ses 16 kHz, tek kanal, 16 bit WAV olmalı.", nameof(request));

        using JsonDocument response = await SendAsync(apiKey, model, MaxAttempts, () =>
        {
            var file = new ByteArrayContent(request.Wav);
            file.Headers.ContentType = new MediaTypeHeaderValue("audio/wav");

            var form = new MultipartFormDataContent
            {
                { file, "file", "ses.wav" },
                { new StringContent(model), "model" },
                { new StringContent("tr"), "languages[]" },
                { new StringContent($"Türkçe iş toplantısı. Konu: {CleanHint(request.Topic)}"), "prompt" }
            };

            foreach (string name in request.Names.Select(CleanHint).Where(n => n.Length > 0))
            {
                form.Add(new StringContent(name), "keywords[]");
            }

            if (request.WithConfidence)
            {
                form.Add(new StringContent("logprobs"), "include[]");
            }

            return new HttpRequestMessage(HttpMethod.Post, "v1/audio/transcriptions") { Content = form };
        }, cancellationToken);

        string text = Read(() => response.RootElement.GetProperty("text").GetString() ?? string.Empty);
        return new AiReply<AiTranscript>(new AiTranscript(text.Trim(), ReadConfidence(response.RootElement)), new AiUsage(0, 0, seconds));
    }

    // store: false → cevap OpenAI'da "saklanan cevaplar"a girmez
    public async Task<AiReply<string>> GenerateAsync(
        string apiKey, string model, AiGenerationRequest request, CancellationToken cancellationToken = default)
    {
        var payload = new JsonObject
        {
            ["model"] = model,
            ["store"] = false,
            ["input"] = new JsonArray(
                new JsonObject { ["role"] = "system", ["content"] = request.Instructions },
                new JsonObject { ["role"] = "user", ["content"] = request.Content }),
            ["text"] = new JsonObject
            {
                ["format"] = new JsonObject
                {
                    ["type"] = "json_schema",
                    ["name"] = request.SchemaName,
                    ["strict"] = true,
                    ["schema"] = request.Schema.DeepClone()   // Aynı istek yedek modele de gidebilir; bir düğüm iki yere bağlanamaz
                }
            }
        };

        using JsonDocument response = await SendJsonAsync(apiKey, model, "v1/responses", payload, cancellationToken);
        return new AiReply<string>(Read(() => ReadOutputText(response.RootElement)), ReadUsage(response.RootElement));
    }

    public async Task<AiReply<IReadOnlyList<float[]>>> EmbedAsync(
        string apiKey, string model, IReadOnlyList<string> texts, CancellationToken cancellationToken = default)
    {
        var input = new JsonArray();
        foreach (string text in texts)
        {
            input.Add((JsonNode)text);
        }

        var payload = new JsonObject { ["model"] = model, ["input"] = input, ["dimensions"] = SearchVectorSize };
        using JsonDocument response = await SendJsonAsync(apiKey, model, "v1/embeddings", payload, cancellationToken);

        IReadOnlyList<float[]> vectors = Read(() => response.RootElement.GetProperty("data").EnumerateArray()
            .OrderBy(item => item.GetProperty("index").GetInt32())
            .Select(item => item.GetProperty("embedding").EnumerateArray().Select(number => number.GetSingle()).ToArray())
            .ToList());

        return new AiReply<IReadOnlyList<float[]>>(vectors, ReadUsage(response.RootElement));
    }

    private Task<JsonDocument> SendJsonAsync(string apiKey, string model, string path, JsonObject payload, CancellationToken cancellationToken)
    {
        string json = payload.ToJsonString();
        return SendAsync(apiKey, model, MaxAttempts, () => new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        }, cancellationToken);
    }

    // Yoğunlukta (429) ve sunucu hatasında (5xx) tekrar dener; istek her denemede yeniden kurulur
    private async Task<JsonDocument> SendAsync(
        string apiKey, string model, int maxAttempts, Func<HttpRequestMessage> createRequest, CancellationToken cancellationToken)
    {
        for (int attempt = 1; ; attempt++)
        {
            (HttpStatusCode status, string body) = await SendOnceAsync(apiKey, model, createRequest, cancellationToken);

            if ((int)status is >= 200 and < 300)
            {
                return Read(() => JsonDocument.Parse(body));
            }

            (string code, string message) = ReadError(body);
            AiFailureKind kind = Classify(status, code);
            bool isTemporary = kind is AiFailureKind.Busy or AiFailureKind.Unavailable;

            if (!isTemporary || attempt >= maxAttempts)
            {
                // 401 mesajında anahtarın bir parçası olabilir: o durumda yazılmaz
                string logged = kind == AiFailureKind.InvalidKey ? "(gizlendi)" : Shorten(message);
                logger.LogWarning("OpenAI isteği reddetti ({Model}). HTTP {Status}, kod {Code}: {Message}", model, (int)status, code, logged);
                throw new AiProviderException(kind);
            }

            await Task.Delay(TimeSpan.FromSeconds(2 * attempt), cancellationToken);
        }
    }

    private async Task<(HttpStatusCode Status, string Body)> SendOnceAsync(
        string apiKey, string model, Func<HttpRequestMessage> createRequest, CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = createRequest();
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        try
        {
            using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
            return (response.StatusCode, await response.Content.ReadAsStringAsync(cancellationToken));
        }
        catch (Exception exception) when (exception is (HttpRequestException or TaskCanceledException) && !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "OpenAI'a ulaşılamadı ({Model}).", model);
            throw new AiProviderException(AiFailureKind.Unavailable);
        }
    }

    private static AiFailureKind Classify(HttpStatusCode status, string code)
    {
        if (code is "insufficient_quota" or "billing_hard_limit_reached")
        {
            return AiFailureKind.NoBalance;
        }

        if (code == "model_not_found")
        {
            return AiFailureKind.ModelNotFound;
        }

        switch (status)
        {
            case HttpStatusCode.Unauthorized: return AiFailureKind.InvalidKey;
            case HttpStatusCode.PaymentRequired: return AiFailureKind.NoBalance;
            case HttpStatusCode.Forbidden: return AiFailureKind.NoPermission;
            case HttpStatusCode.NotFound: return AiFailureKind.ModelNotFound;
            case HttpStatusCode.TooManyRequests: return AiFailureKind.Busy;
            default: return (int)status >= 500 ? AiFailureKind.Unavailable : AiFailureKind.Rejected;
        }
    }

    // Hata gövdesi: { "error": { "code": "...", "type": "...", "message": "..." } }
    private static (string Code, string Message) ReadError(string body)
    {
        try
        {
            JsonNode? error = JsonNode.Parse(body)?["error"];
            string code = error?["code"]?.ToString() ?? error?["type"]?.ToString() ?? "yok";
            return (code, error?["message"]?.ToString() ?? "yok");
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException)
        {
            return ("yok", "okunamadı");
        }
    }
    // Konu ve adlar kullanıcının yazdığı metinlerdir: OpenAI satır sonu ile < ve > işaretini kabul etmiyor
    private static string CleanHint(string text)
    {
        string cleaned = new string(text.Where(c => !char.IsControl(c) && c != '<' && c != '>').ToArray()).Trim();
        return cleaned.Length <= MaxHintLength ? cleaned : cleaned[..MaxHintLength];
    }

    // Her kelime parçasının olasılığının ortalaması; model vermediyse null
    private static double? ReadConfidence(JsonElement root)
    {
        if (!root.TryGetProperty("logprobs", out JsonElement logprobs) || logprobs.ValueKind != JsonValueKind.Array || logprobs.GetArrayLength() == 0)
        {
            return null;
        }

        return Read(() => Math.Round(Math.Exp(logprobs.EnumerateArray().Average(token => token.GetProperty("logprob").GetDouble())), 3));
    }

    // Cevap metni: output listesindeki "message" öğelerinin "output_text" parçaları
    private static string ReadOutputText(JsonElement root)
    {
        var text = new StringBuilder();
        foreach (JsonElement item in root.GetProperty("output").EnumerateArray())
        {
            if (item.GetProperty("type").GetString() != "message")
            {
                continue;
            }

            foreach (JsonElement part in item.GetProperty("content").EnumerateArray())
            {
                if (part.GetProperty("type").GetString() == "output_text")
                {
                    text.Append(part.GetProperty("text").GetString());
                }
            }
        }

        return text.ToString();
    }

    // Responses: input_tokens + output_tokens, Embeddings: prompt_tokens
    private static AiUsage ReadUsage(JsonElement root)
    {
        if (!root.TryGetProperty("usage", out JsonElement usage) || usage.ValueKind != JsonValueKind.Object)
        {
            return new AiUsage(0, 0, 0);
        }

        long input = ReadCount(usage, "input_tokens") + ReadCount(usage, "prompt_tokens");
        return new AiUsage(input, ReadCount(usage, "output_tokens"), 0);
    }

    private static long ReadCount(JsonElement usage, string name)
    {
        return usage.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.Number ? value.GetInt64() : 0;
    }

    // Beklenmeyen biçimdeki cevap tek bir hataya çevrilir
    private static T Read<T>(Func<T> read)
    {
        try
        {
            return read();
        }
        catch (Exception exception) when (exception is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            throw new AiProviderException(AiFailureKind.UnreadableAnswer);
        }
    }

    private static string Shorten(string message)
    {
        return message.Length <= MaxLoggedMessageLength ? message : message[..MaxLoggedMessageLength];
    }
}