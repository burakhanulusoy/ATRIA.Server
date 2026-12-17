namespace ATRIA.Domain.Entities;

// İşlem kaydındaki tek bir değişiklik: "Ünvan: Frontend Geliştirici → Kıdemli Frontend Geliştirici".
// Kaydın içinde JSON olarak durur (ayrı tablo değil).
public class AuditLogChange
{
    public string Field { get; set; } = string.Empty;   // Türkçe alan adı, kayıt anındaki haliyle: "Ünvan"
    public string? Before { get; set; }                  // Değer yoksa boş
    public string? After { get; set; }

    // KVKK: T.C. no, adres, telefon, e-posta, doğum tarihi, acil durum kişisi gibi alanlarda değer YAZILMAZ;
    // sadece alanın değiştiği kaydedilir (Before ve After boş kalır, ekranda "Değer gösterilmez").
    public bool IsHidden { get; set; }
}