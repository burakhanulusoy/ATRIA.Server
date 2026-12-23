namespace ATRIA.API.AiTrial;

// TOPLANTI ÖZETİ DENEMESİ (23 Aralık 2026). Ana koda karışmaz: bu klasör ve wwwroot/dev/ai-trial.html silinince deneme de gider.
// Secrets.json'daki "OpenAi" bölümü. Zorunlu olan sadece ApiKey; model adı ve fiyat istenirse aynı bölümden değiştirilir.
public class AiTrialOptions
{
    public const string SectionName = "OpenAi";

    public string ApiKey { get; set; } = string.Empty;   // GİZLİ: sadece Secrets.json

    public string TranscriptionModel { get; set; } = "gpt-transcribe";   // Ses -> yazı
    public string SummaryModel { get; set; } = "gpt-6.2-sol";            // Yazı -> özet

    // Ekrandaki tahmini masraf için (dolar). Kesin tutar OpenAI'ın kendi sayfasında.
    public decimal TranscriptionPricePerMinute { get; set; } = 0.0045m;
    public decimal InputPricePerMillionTokens { get; set; } = 2m;
    public decimal OutputPricePerMillionTokens { get; set; } = 10m;
}