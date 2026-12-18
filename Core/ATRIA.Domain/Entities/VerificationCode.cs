using ATRIA.Domain.Entities.Common;
using ATRIA.Domain.Enums;
using System.Net;

namespace ATRIA.Domain.Entities;

// Gönderilen bir doğrulama kodu (SMS ya da e-posta). Kodun KENDİSİ değil HMAC özeti tutulur:
// veritabanı sızsa bile kodlar okunamaz, anahtar olmadan da özet üretilemez.
// CompanyEntity değil BaseEntity: uygulama sahibinin de hesabı var ve onun şirketi yok.
// Kararlar: proje notları, "Profilim P3 kararları (18 Aralık 2026)".
public class VerificationCode : BaseEntity
{
    // Kodun sahibi
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public VerificationPurpose Purpose { get; set; }
    public VerificationChannel Channel { get; set; }

    // HMAC-SHA256 (hex, 64 karakter): kodun özeti (kayıt Id'si + amaç + kod) ve gittiği numaranın ya da adresin özeti
    public string CodeHash { get; set; } = string.Empty;
    public string DestinationHash { get; set; } = string.Empty;

    // Geçerlilik bitişi (UTC): gönderimden 3 dakika sonra
    public DateTime ExpiresAt { get; set; }

    // Yanlış girilme sayısı; 5 olunca kod geçersiz sayılır
    public int FailedAttempts { get; set; }

    // Doğru girildiği an (tek kullanımlık). Doluysa kod bir daha kullanılamaz.
    public DateTime? UsedAt { get; set; }

    // Geçersiz kılındığı an: yeni kod gönderildi ya da 5 hak bitti
    public DateTime? InvalidatedAt { get; set; }

    // Kodu isteyen IP (aynı IP'den birçok hesaba kod istenmesini fark etmek için)
    public IPAddress? IpAddress { get; set; }
}