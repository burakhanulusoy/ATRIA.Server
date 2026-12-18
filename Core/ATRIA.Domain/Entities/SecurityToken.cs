using ATRIA.Domain.Entities.Common;
using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Entities;

// Tek kullanımlık güvenlik bileti (şifre sıfırlama bileti, "Bu işlemi ben yapmadım" bağlantısı).
// Biletin KENDİSİ değil SHA-256 özeti tutulur (refresh token'daki gibi): veritabanı sızsa bile biletler kullanılamaz.
// Bilet 32 bayt rastgele olduğu için tahmin edilemez; özetinde anahtar (HMAC) gerekmez.
// CompanyEntity değil BaseEntity: uygulama sahibinin de hesabı var ve onun şirketi yok.
// Kararlar: proje notları, "Profilim P4 kararları (18 Aralık 2026)".
public class SecurityToken : BaseEntity
{
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public SecurityTokenPurpose Purpose { get; set; }

    // SHA-256 (hex, 64 karakter)
    public string TokenHash { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }    // UTC

    public DateTime? UsedAt { get; set; }      // Kullanıldığı an (tek kullanımlık)
    public DateTime? RevokedAt { get; set; }   // Yeni bilet verildiği için iptal edildiği an
}