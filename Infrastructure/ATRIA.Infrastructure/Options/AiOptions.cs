namespace ATRIA.Infrastructure.Options;

// appsettings'teki "Ai" bölümü. API anahtarı burada DEĞİL: panelden girilir, veritabanında şifreli durur.
//   appsettings.json:             "Provider": "OpenAi"
//   appsettings.Development.json: "Provider": "Fake"   (gerçek OpenAI'ı denerken Secrets.json'a "Ai:Provider": "OpenAi")
public class AiOptions
{
    public const string SectionName = "Ai";

    public string Provider { get; set; } = string.Empty;   // AiProviders.Fake ya da AiProviders.OpenAi
    public string BaseUrl { get; set; } = "https://api.openai.com";
    public int TimeoutSeconds { get; set; } = 120;         // Uzun toplantının özeti bir dakikayı geçebilir
}

public static class AiProviders
{
    public const string Fake = "Fake";       // Sadece geliştirme: istek gitmez, hazır cevap döner, masraf olmaz
    public const string OpenAi = "OpenAi";
}