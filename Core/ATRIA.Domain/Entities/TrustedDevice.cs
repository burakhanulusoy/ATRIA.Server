using ATRIA.Domain.Entities.Common;

namespace ATRIA.Domain.Entities;

// "Bu cihaza 30 gün güven": bu cihazda girişte kod sorulmaz. Kişiye ve cihaza özeldir.
// Cihazdaki anahtarın KENDİSİ değil SHA-256 özeti tutulur (refresh token'daki gibi). IP adresi saklanmaz (KVKK, en az veri).
// CompanyEntity değil BaseEntity: uygulama sahibinin de cihazı var ve onun şirketi yok.
// Güvenin başladığı an CreatedAt'tir. Kararlar: proje notları, "İki adımlı giriş kararları (23 Aralık 2026)".
public class TrustedDevice : BaseEntity
{
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public string TokenHash { get; set; } = string.Empty;    // SHA-256 (hex, 64 karakter)
    public string DeviceName { get; set; } = string.Empty;   // "Chrome · Windows"

    public DateTime LastUsedAt { get; set; }   // Bu cihazla son giriş (UTC)
    public DateTime ExpiresAt { get; set; }    // Güvenildiği günden 30 gün sonra; girişte UZAMAZ (UTC)
    public DateTime? RevokedAt { get; set; }   // Kaldırıldı ya da şifre / telefon değişince silindi
}