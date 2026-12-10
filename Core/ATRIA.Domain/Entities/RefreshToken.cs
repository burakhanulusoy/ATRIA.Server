using ATRIA.Domain.Entities.Common;

namespace ATRIA.Domain.Entities;

// Kullanıcının refresh token'ı. Her girişte (ve her yenilemede) bir tane oluşur.
// CompanyEntity değil BaseEntity: uygulama sahibinin de token'ı var ve onun şirketi yok.
// Token'ın KENDİSİ değil HASH'İ tutulur (şifrelerdeki gibi): veritabanı sızsa bile token'lar kullanılamaz.
public class RefreshToken : BaseEntity
{
    // Token'ın sahibi
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;

    // Token'ın SHA-256 hash'i. Gelen token hash'lenip bununla karşılaştırılır.
    public string TokenHash { get; set; } = string.Empty;

    // Geçerlilik bitişi (UTC). "Oturumum açık kalsın" → 30 gün, değilse 12 saat.
    public DateTime ExpiresAt { get; set; }

    // "Oturumum açık kalsın" seçili miydi? Yenilenen token da aynı süreyle üretilsin diye saklıyoruz.
    public bool IsRememberMe { get; set; }

    // İptal zamanı. Doluysa token artık kullanılamaz (yenilendi, çıkış yapıldı ya da güvenlik nedeniyle iptal edildi).
    public DateTime? RevokedAt { get; set; }
}