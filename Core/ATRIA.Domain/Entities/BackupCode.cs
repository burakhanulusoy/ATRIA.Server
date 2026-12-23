using ATRIA.Domain.Entities.Common;

namespace ATRIA.Domain.Entities;

// Uygulama sahibinin tek kullanımlık yedek giriş kodu. Onun İK'sı yok: telefonuna ulaşamazsa bu kodlarla girer.
// Kodun KENDİSİ değil HMAC özeti tutulur; kodlar ekranda bir kez gösterilir.
// Kararlar: proje notları, "İki adımlı giriş kararları (23 Aralık 2026)".
public class BackupCode : BaseEntity
{
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public Guid BatchId { get; set; }                       // Birlikte üretilen 10 kod aynı takımdadır
    public string CodeHash { get; set; } = string.Empty;    // HMAC-SHA256 (hex, 64 karakter)

    public DateTime? ConfirmedAt { get; set; }   // "Kaydettim" denildiği an. Boşsa kod henüz geçerli DEĞİL.
    public DateTime? UsedAt { get; set; }        // Girişte kullanıldı (tek kullanımlık)
    public DateTime? RevokedAt { get; set; }     // Yerine yeni takım geldi
}