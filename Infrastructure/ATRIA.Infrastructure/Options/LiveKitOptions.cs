namespace ATRIA.Infrastructure.Options;

// appsettings.json + Secrets.json'daki "LiveKit" bölümü. Sadece Infrastructure kullandığı için burada.
public class LiveKitOptions
{
    public const string SectionName = "LiveKit";

    // API'nin LiveKit'e komut gönderdiği adres (oda aç, sessize al, çıkar). Geliştirmede http://localhost:7880
    public string ServerUrl { get; set; } = string.Empty;

    // Tarayıcının bağlandığı adres. Geliştirmede ws://localhost:7880; canlıda wss://... olacak
    public string ClientUrl { get; set; } = string.Empty;

    public string ApiKey { get; set; } = string.Empty;      // Anahtar adı (gizli değil): appsettings.json
    public string ApiSecret { get; set; } = string.Empty;   // GİZLİ: sadece Secrets.json

    // Son kişi çıktıktan sonra oda kaç saniye açık kalsın (proje kuralı: 5 dakika)
    public int DepartureTimeoutSeconds { get; set; } = 300;

    // Açılan odaya kimse girmezse kaç saniye sonra kapansın
    public int EmptyTimeoutSeconds { get; set; } = 300;

    // Giriş biletinin geçerlilik süresi. Bilet sadece BAĞLANIRKEN kontrol edilir; süre dolsa da içerideki düşmez.
    public int TokenLifetimeMinutes { get; set; } = 60;
}