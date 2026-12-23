using ATRIA.Domain.Entities.Common;
using ATRIA.Domain.Enums;
using System.Net;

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


    // "Bu işlemi ben yapmadım" (P8) bağlantısının sayfasında gösterilen işlem: e-postanın konusu, zamanı, IP ve cihaz.
    // Bilet e-postayla aynı istekte verildiği için IP ve cihaz o işlemi yapanınkidir. Şifre sıfırlama biletinde boş.
    public string? ContextTitle { get; set; }           // "Şifreniz değiştirildi"
    public DateTime? ContextOccurredAt { get; set; }    // UTC
    public IPAddress? ContextIpAddress { get; set; }
    public string? ContextDevice { get; set; }          // "Chrome · Windows"


    // Giriş bileti (iki adımlı giriş). Diğer biletlerde boş.
    public bool IsRememberMe { get; set; }              // "Oturumum açık kalsın" (kod doğrulanınca açılan oturuma geçer)
    public int FailedAttempts { get; set; }             // Bu biletle girilen yanlış yedek kod sayısı (5'te bilet geçersiz)
    public string? StampFingerprint { get; set; }       // Bilet verildiği andaki güvenlik damgasının özeti; damga değişince bilet geçmez
}