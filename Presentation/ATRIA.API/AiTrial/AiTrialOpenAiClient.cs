using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ATRIA.API.AiTrial;

// OpenAI ile konuşan TEK yer: sesi yazıya çevirir, metinden JSON biçiminde cevap alır.
// Anahtar, ses ve konuşma metni log'a YAZILMAZ.
// İstekler, isteği yapan sayfa kapansa da yarıda kesilmez (iptal alınmaz): söylenen son cümle kaybolmasın.
public class AiTrialOpenAiClient(HttpClient httpClient, IOptions<AiTrialOptions> options, ILogger<AiTrialOpenAiClient> logger)
{
    private const int MaxAttempts = 3;

    // Deneme açılmadan önce anahtar, bakiye ve iki model gerçekten çalışıyor mu? Çalışmıyorsa AiTrialException.
    public async Task CheckAsync()
    {
        if (string.IsNullOrWhiteSpace(options.Value.ApiKey))
        {
            throw new AiTrialException("Secrets.json'da 'OpenAi:ApiKey' bulunamadı.");
        }

        await TranscribeAsync(WavAudio.CreateSilence(), "Deneme", []);

        var schema = new JsonObject
        {
            ["type"] = "object",
            ["additionalProperties"] = false,
            ["required"] = new JsonArray("ok"),
            ["properties"] = new JsonObject { ["ok"] = new JsonObject { ["type"] = "boolean" } }
        };
        await GenerateAsync<JsonObject>("Sadece istenen JSON'u döndür.", "ok alanını true yap.", "check", schema);
    }

    // names: katılımcı adları. Model bu adları duyunca doğru yazsın diye ipucu olarak gider.
    public async Task<(string Text, decimal Cost)> TranscribeAsync(byte[] wav, string title, IReadOnlyList<string> names)
    {
        AiTrialOptions settings = options.Value;

        using JsonDocument response = await SendAsync(settings.TranscriptionModel, () =>
        {
            var file = new ByteArrayContent(wav);
            file.Headers.ContentType = new MediaTypeHeaderValue("audio/wav");

            var form = new MultipartFormDataContent
            {
                { file, "file", "ses.wav" },
                { new StringContent(settings.TranscriptionModel), "model" },
                { new StringContent("tr"), "languages[]" },
                { new StringContent($"Türkçe iş toplantısı. Konu: {title}"), "prompt" }
            };

            foreach (string name in names)
            {
                form.Add(new StringContent(name), "keywords[]");
            }

            return new HttpRequestMessage(HttpMethod.Post, "v1/audio/transcriptions") { Content = form };
        });

        string text = response.RootElement.GetProperty("text").GetString() ?? string.Empty;
        double seconds = WavAudio.ReadSeconds(wav) ?? 0;
        decimal cost = (decimal)(seconds / 60) * settings.TranscriptionPricePerMinute;

        return (text.Trim(), cost);
    }

    // Verilen şemaya uyan JSON cevabı alır ve T'ye çevirir. store: false → cevap OpenAI'da "saklanan cevaplar"a girmez.
    public async Task<(T Result, decimal Cost)> GenerateAsync<T>(string instructions, string content, string schemaName, JsonObject schema)
    {
        AiTrialOptions settings = options.Value;

        var payload = new JsonObject
        {
            ["model"] = settings.SummaryModel,
            ["store"] = false,
            ["input"] = new JsonArray(
                new JsonObject { ["role"] = "system", ["content"] = instructions },
                new JsonObject { ["role"] = "user", ["content"] = content }),
            ["text"] = new JsonObject
            {
                ["format"] = new JsonObject
                {
                    ["type"] = "json_schema",
                    ["name"] = schemaName,
                    ["strict"] = true,
                    ["schema"] = schema
                }
            }
        };
        string json = payload.ToJsonString();

        using JsonDocument response = await SendAsync(settings.SummaryModel, () =>
        {
            return new HttpRequestMessage(HttpMethod.Post, "v1/responses")
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
        });

        T? result;
        try
        {
            result = JsonSerializer.Deserialize<T>(ReadOutputText(response.RootElement), JsonSerializerOptions.Web);
        }
        catch (JsonException exception)
        {
            logger.LogWarning(exception, "OpenAI cevabı beklenen biçimde değil ({Schema}).", schemaName);
            result = default;
        }

        if (result is null)
        {
            throw new AiTrialException("Yapay zekânın cevabı okunamadı. Tekrar deneyebilirsin.");
        }

        return (result, ReadCost(response.RootElement, settings));
    }

    // İsteği gönderir. Yoğunluk (429) ve sunucu hatasında (5xx) en fazla 3 kez dener; istek her denemede yeniden kurulur.
    private async Task<JsonDocument> SendAsync(string model, Func<HttpRequestMessage> createRequest)
    {
        for (int attempt = 1; ; attempt++)
        {
            using HttpRequestMessage request = createRequest();
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.Value.ApiKey.Trim());

            HttpResponseMessage response;
            string body;
            try
            {
                response = await httpClient.SendAsync(request);
                body = await response.Content.ReadAsStringAsync();
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
            {
                logger.LogWarning(exception, "OpenAI'a ulaşılamadı ({Model}).", model);
                throw new AiTrialException("OpenAI'a şu an ulaşılamadı. Anahtarın yanlış olmayabilir, biraz sonra tekrar dene.");
            }

            using (response)
            {
                if (response.IsSuccessStatusCode)
                {
                    return JsonDocument.Parse(body);
                }

                (string code, string message) = ReadError(body);
                bool isBusy = response.StatusCode == HttpStatusCode.TooManyRequests && !IsQuotaError(code);
                bool canRetry = attempt < MaxAttempts && (isBusy || (int)response.StatusCode >= 500);

                if (!canRetry)
                {
                    // 401 mesajında anahtarın bir parçası olabilir: o durumda mesaj yazılmaz
                    string logged = response.StatusCode == HttpStatusCode.Unauthorized ? "(gizlendi)" : message;
                    logger.LogWarning("OpenAI isteği reddetti ({Model}). HTTP {Status}, kod {Code}: {Message}",
                        model, (int)response.StatusCode, code, logged);

                    throw new AiTrialException(Describe(response.StatusCode, code, model));
                }
            }

            await Task.Delay(TimeSpan.FromSeconds(2 * attempt));
        }
    }

    private static string Describe(HttpStatusCode status, string code, string model)
    {
        if (status == HttpStatusCode.Unauthorized)
        {
            return "OpenAI anahtarı geçersiz. Baştan sona kopyaladığından emin ol.";
        }

        if (IsQuotaError(code))
        {
            return "Anahtar doğru ama OpenAI hesabında bakiye yok.";
        }

        if (status == HttpStatusCode.NotFound || code == "model_not_found")
        {
            return $"'{model}' adında bir model bulunamadı ya da bu anahtarla kullanılamıyor.";
        }

        if (status == HttpStatusCode.Forbidden)
        {
            return $"Bu anahtarın '{model}' modelini kullanma izni yok.";
        }

        if (status == HttpStatusCode.TooManyRequests)
        {
            return "OpenAI şu an çok yoğun. Biraz sonra tekrar dene.";
        }

        return $"OpenAI isteği kabul etmedi (HTTP {(int)status}). Ayrıntı Seq'te.";
    }

    private static bool IsQuotaError(string code)
    {
        return code == "insufficient_quota" || code == "billing_hard_limit_reached";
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

    private static decimal ReadCost(JsonElement root, AiTrialOptions settings)
    {
        if (!root.TryGetProperty("usage", out JsonElement usage) || usage.ValueKind != JsonValueKind.Object)
        {
            return 0;
        }

        decimal inputTokens = usage.GetProperty("input_tokens").GetInt64();
        decimal outputTokens = usage.GetProperty("output_tokens").GetInt64();

        return (inputTokens * settings.InputPricePerMillionTokens + outputTokens * settings.OutputPricePerMillionTokens) / 1_000_000m;
    }
}