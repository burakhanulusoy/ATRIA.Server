namespace ATRIA.Infrastructure.Options;

// appsettings'teki "Turnstile" bölümü (işlem kaydı 5b).
//   appsettings.json:             "Enabled": true
//   appsettings.Development.json: "Enabled": false   (Angular'da giriş sayfası yazılınca true yapılacak)
// Gerçek SecretKey Secrets.json'da (Turnstile:SecretKey); appsettings dosyalarına YAZILMAZ.
public class TurnstileOptions
{
    public const string SectionName = "Turnstile";

    public bool Enabled { get; set; } = true;                 // Ayar unutulursa AÇIK sayılır (güvenli taraf)
    public string SecretKey { get; set; } = string.Empty;     // Secrets.json
    public string BaseUrl { get; set; } = "https://challenges.cloudflare.com";
    public int TimeoutSeconds { get; set; } = 5;
}