namespace ATRIA.Application.Features.AuditLogs.Results;

// İşlem kaydı ekranının Güvenlik bölümü (seçili dönem). Sadece şirkete bağlanabilen denemeler sayılır
// (olmayan kullanıcı adıyla yapılanlar şirketsiz tutulur, müdür görmez).
public class AuditLogSecurityResult
{
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }

    public int ForbiddenCount { get; set; }                   // Yetkisiz işlem denemesi
    public int RateLimitedCount { get; set; }                 // İstek sınırına takılma
    public int RateLimitedIpCount { get; set; }               // Kaç farklı adresten ("Hepsi 203.0.113.47 adresinden")
    public string? RateLimitedTopIpAddress { get; set; }      // En çok takılan adres

    // Hesap bilgisi değişikliği ("Şifre 3, e-posta 1, telefon 1"). Olaylar Profilim modülünde yazılmaya başlar.
    public int AccountChangeCount { get; set; }
    public int PasswordChangeCount { get; set; }
    public int EmailChangeCount { get; set; }
    public int PhoneChangeCount { get; set; }

    // Başarısız girişler, günün saatine göre (Türkiye saati): 24 sayı, 0 = 00:00-01:00
    public int FailedLoginCount { get; set; }
    public List<int> FailedLoginsByHour { get; set; } = [];

    // En çok deneme gelen ilk 5 adres ve kalanlar ("Diğer 2 adresten toplam 2 deneme")
    public List<AuditLogIpAttemptResult> TopIps { get; set; } = [];
    public int OtherIpCount { get; set; }
    public int OtherAttemptCount { get; set; }
}

public class AuditLogIpAttemptResult
{
    public string IpAddress { get; set; } = string.Empty;     // Ekranda görünen
    public string IpAddressValue { get; set; } = string.Empty;// Satıra tıklayınca liste ip süzgeciyle açılır
    public string? Device { get; set; }                       // Son denemenin cihazı ("Betik (python-requests)")
    public int AttemptCount { get; set; }
    public int AccountCount { get; set; }                     // Kaç farklı hesap denendi
    public DateTime LastAttemptAt { get; set; }
    public AuditIpStatus Status { get; set; }
}

// Adresin durumu, öncelik sırasıyla: istek sınırı > hesap kilitlendi > sonra başarılı giriş > hiçbiri
public enum AuditIpStatus
{
    None = 0,
    LaterSucceeded = 1,     // "Sonra başarılı giriş" (büyük ihtimalle şifresini yanlış yazan çalışan)
    AccountLocked = 2,      // "Hesap kilitlendi"
    RateLimited = 3         // "İstek sınırına takıldı"
}