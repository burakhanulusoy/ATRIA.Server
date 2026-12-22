namespace ATRIA.Infrastructure.Options;

// appsettings.json + Secrets.json'daki "LiveKit" bölümü. Sadece Infrastructure kullandığı için burada.
//   UseCloud false (varsayılan): bilgisayardaki LiveKit (Docker). ServerUrl, ClientUrl, ApiKey appsettings.json'dan,
//                                ApiSecret Secrets.json'dan. Ücretsiz Cloud kotası harcanmaz.
//   UseCloud true:               LiveKit Cloud. Tünel adresiyle başka bilgisayarda ve telefonda da toplantı ve arama çalışır.
//                                Bu dört alan "LiveKit:Cloud" bölümünden doldurulur (LiveKitServiceRegistration).
public class LiveKitOptions
{
    public const string SectionName = "LiveKit";

    // Secrets.json'da açılır ("LiveKit:UseCloud": true). appsettings.json'da false kalır ki repoya açık gitmesin.
    public bool UseCloud { get; set; }

    // API'nin LiveKit'e komut gönderdiği adres (oda aç, sessize al, çıkar). Docker'da http://localhost:7880
    public string ServerUrl { get; set; } = string.Empty;

    // Tarayıcının bağlandığı adres. Docker'da ws://localhost:7880; Cloud'da wss://...livekit.cloud
    public string ClientUrl { get; set; } = string.Empty;

    public string ApiKey { get; set; } = string.Empty;      // Docker'daki anahtarın adı (gizli değil): appsettings.json
    public string ApiSecret { get; set; } = string.Empty;   // GİZLİ: sadece Secrets.json

    // LiveKit Cloud projesinin bilgileri (üçü de Secrets.json'da). Sadece UseCloud açıkken okunur.
    public LiveKitCloudOptions Cloud { get; set; } = new();

    // Son kişi çıktıktan sonra oda kaç saniye açık kalsın (proje kuralı: 5 dakika)
    public int DepartureTimeoutSeconds { get; set; } = 300;

    // Açılan odaya kimse girmezse kaç saniye sonra kapansın
    public int EmptyTimeoutSeconds { get; set; } = 300;

    // Giriş biletinin geçerlilik süresi. Bilet sadece BAĞLANIRKEN kontrol edilir; süre dolsa da içerideki düşmez.
    public int TokenLifetimeMinutes { get; set; } = 60;
}

// Secrets.json: "LiveKit:Cloud:Url", "LiveKit:Cloud:ApiKey", "LiveKit:Cloud:ApiSecret"
public class LiveKitCloudOptions
{
    public string Url { get; set; } = string.Empty;         // wss://proje-adi.livekit.cloud
    public string ApiKey { get; set; } = string.Empty;
    public string ApiSecret { get; set; } = string.Empty;   // GİZLİ
}