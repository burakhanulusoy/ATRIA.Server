namespace ATRIA.Application.Features.SecurityMonitoring.Results;

// GET /api/admin/security: Güvenlik sayfasının tamamı (onaylı OwnerSecurity tasarımı).
// Kişi adı, kullanıcı adı ve kişi numarası bilerek YOK: sadece şirket adı, sayılar ve IP adresleri.
public class SecurityOverviewResult
{
    public string Period { get; set; } = string.Empty;      // "24h", "7d", "30d"
    public DateTime From { get; set; }                      // UTC
    public DateTime To { get; set; }

    // Grafiğin çubukları: i. çubuk BucketStarts[i]'de başlar, BucketHours sürer (1 ya da 24 saat)
    public int BucketHours { get; set; }
    public IReadOnlyList<DateTime> BucketStarts { get; set; } = [];

    public List<SecurityAttentionResult> Attentions { get; set; } = [];   // En yeni önce, en fazla 5
    public int MoreAttentionCount { get; set; }                           // Gösterilmeyen olay sayısı

    public List<SecurityEventResult> Events { get; set; } = [];           // 6 kart; hepsi birden gelir, karta basınca istek gitmez
    public List<SecurityIpResult> TopIps { get; set; } = [];              // En fazla 5


}

public enum SecurityEventType
{
    FailedLogin = 1,
    AccountLocked = 2,
    RateLimited = 3,
    BotCheckFailed = 4,
    InvalidSession = 5,
    Forbidden = 6
}

public class SecurityEventResult
{
    public SecurityEventType Type { get; set; }
    public string Name { get; set; } = string.Empty;       // "Başarısız giriş"
    public int Count { get; set; }
    public int PreviousCount { get; set; }
    public int? ChangePercent { get; set; }                // 31, -14, 0. Önceki dönem 0 ise boş
    public List<int> Counts { get; set; } = [];            // Çubuk başına sayı (BucketStarts ile aynı sırada)

    public List<SecurityCompanyCountResult> Companies { get; set; } = [];   // Çoktan aza, en fazla 6
    public int OtherCompanyCount { get; set; }             // Listeye sığmayan şirket sayısı...
    public int OtherCompaniesTotal { get; set; }           // ...ve toplam olayları
    public int WithoutCompanyCount { get; set; }           // "Şirketi belli olmayan": şirket kodu ya da kullanıcı adı yanlış
}

public record SecurityCompanyCountResult(Guid CompanyId, string Name, int Count);

public enum SecurityAttentionKind
{
    LoginAttack = 1,        // Yoğun başarısız giriş ya da birden çok hesap denemesi
    SessionKeyReused = 2,   // Kullanılmış oturum anahtarı tekrar denendi
    SmsAbuse = 3,           // Şüpheli doğrulama kodu istekleri
    AccountSecured = 4,     // "Bu işlemi ben yapmadım"
    ManagerLocked = 5       // Müdür hesabı kilitlendi
}

public class SecurityAttentionResult
{
    public SecurityAttentionKind Kind { get; set; }
    public string Title { get; set; } = string.Empty;      // "Aynı adresten 5 hesap denendi"
    public string Detail { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; }
    public DateTime LastSeenAt { get; set; }
    public string? IpAddress { get; set; }

    public bool LoggedInAfter { get; set; }                // Saldırıdan sonra bu adresten giriş yapıldı: kart öne çıksın
}

public class SecurityIpResult
{
    public string IpAddress { get; set; } = string.Empty;

    public int TotalCount { get; set; }                    // 6 olay türünün toplamı
    public int FailedLoginCount { get; set; }
    public int AccountCount { get; set; }                  // Kaç farklı hesap denendi (Atria'da olmayan adlar sayılamaz)
    public int CompanyCount { get; set; }
    public DateTime LastEventAt { get; set; }
    public SecurityIpStatus Status { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public bool LoggedInAfter { get; set; }                // Son hatalı denemeden sonra giriş yapıldı
}

// Öncelik sırasıyla: istek sınırı > hesap kilitlendi > bot doğrulaması > sonra giriş yapıldı > sınırın altında
public enum SecurityIpStatus
{
    BelowLimit = 1,
    LoggedInAfter = 2,
    BotCheckFailed = 3,
    AccountLocked = 4,
    RateLimited = 5
}