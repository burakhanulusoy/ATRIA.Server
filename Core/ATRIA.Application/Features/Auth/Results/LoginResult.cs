using ATRIA.Application.Features.Companies.Results;

namespace ATRIA.Application.Features.Auth.Results;

// Başarılı girişte Angular'a dönen bilgiler.
public class LoginResult
{
    // Doluysa giriş BİTMEDİ: şifre doğru, kod bekleniyor. Diğer alanlar boştur; Angular kod ekranını açar.
    public LoginChallengeResult? TwoFactor { get; set; }
    public string AccessToken { get; set; } = string.Empty;   // Angular her istekte bunu gönderecek
    public DateTime ExpiresAt { get; set; }                   // Token'ın bitiş zamanı (UTC)

    // YENİ: Yeni access token almak için. Sadece giriş ve yenilemede dolu; KVKK ve şifre adımlarında boş
    // (Angular elindeki refresh token'ı kullanmaya devam eder).
    public string? RefreshToken { get; set; }
    public DateTime? RefreshTokenExpiresAt { get; set; }

    // Sadece uygulama sahibinde dolu: RequiresSetup true → "Yedek kodlarınızı kaydedin" ekranı, IsLow true → uyarı.
    public BackupCodeStatus? BackupCodes { get; set; }

    // "Bu cihaza 30 gün güven" işaretlendiyse cihazın anahtarı; SADECE bu cevapta bir kez döner.
    // Angular kullanıcı başına saklar ve isteklerde X-Trusted-Device başlığında gönderir.
    public string? TrustedDeviceToken { get; set; }
    public DateTime? TrustedDeviceExpiresAt { get; set; }

    // Ekranın üst köşesinde görünen bilgiler (her seferinde ayrıca istek atmamak için)
    public string FullName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? ProfilePhotoUrl { get; set; }
    public string? CompanyName { get; set; }                  // Uygulama sahibinde boş
    public List<string> Roles { get; set; } = new List<string>();

    // Angular bunlara bakıp kullanıcıyı doğru ekrana yönlendirir:
    public bool RequiresPasswordChange { get; set; }   // true → "Yeni şifre belirleme" ekranı (geçici şifreyle girdi)
    public bool RequiresKvkkConsent { get; set; }      // true → KVKK onay ekranı

    // Angular bu sürümün metnini gösterir (metin Angular'da, sürüm numarasıyla eşleşir)
    public int KvkkNoticeVersion { get; set; }
    // true → daha önce onaylamış, metin değişti: ekranda "Aydınlatma metni güncellendi" başlığı
    public bool IsKvkkNoticeUpdated { get; set; }


    // Abonelik uyarısı (O2): bitişe 7 gün ya da daha az kaldıysa müdüre, süresi dolup ek süredeyse herkese. Yoksa null.
    // Angular ekranın üstünde uyarı bandı olarak gösterir.
    public SubscriptionNotice? Subscription { get; set; }

}