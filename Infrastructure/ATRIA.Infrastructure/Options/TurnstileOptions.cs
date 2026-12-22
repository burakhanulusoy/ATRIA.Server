namespace ATRIA.Infrastructure.Options;

// appsettings'teki "Turnstile" bölümü (işlem kaydı 5b).
//   appsettings.Development.json: SecretKey = Cloudflare'in herkese açık TEST anahtarı (sadece "XXXX.DUMMY.TOKEN.XXXX"i kabul eder)
//   Canlı: gerçek SecretKey Secrets.json'da (Turnstile:SecretKey); appsettings.json'a YAZILMAZ.
// Geliştirmede gerçek anahtarla denemek için Secrets.json'a yazılır (Development dosyasındaki test anahtarını ezer),
// deneme bitince silinir.
public class TurnstileOptions
{
    public const string SectionName = "Turnstile";

    public string SecretKey { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = "https://challenges.cloudflare.com";
    public int TimeoutSeconds { get; set; } = 5;
}