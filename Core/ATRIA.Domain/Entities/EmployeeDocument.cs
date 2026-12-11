using ATRIA.Domain.Entities.Common;
using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Entities;

// Özlük dosyasındaki bir belge. Dosyanın kendisi AWS S3'te; burada sadece bilgileri ve S3'teki yeri tutulur.
// GEÇMİŞ KORUNUR: Belge yenilenince eskisi SİLİNMEZ, IsCurrent = false olur ("belge yenilenince eskisi geçmişte kalır").
public class EmployeeDocument : CompanyEntity
{
    // Belgenin sahibi (çalışan)
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public DocumentType Type { get; set; }

    // Yüklenen dosyanın orijinal adı ("kimlik_onur_demirtas.pdf"), türü ("application/pdf") ve boyutu.
    // Ekranda "kimlik_onur_demirtas.pdf · 412 KB" olarak görünür.
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeInBytes { get; set; }

    // S3'teki yeri (anahtar). Örnek: "companies/{şirketId}/employees/{kişiId}/documents/{belgeId}.pdf"
    // Bu bir link DEĞİL: dosya kapalı depoda; açmak için kısa süreli imzalı link üretilecek.
    public string StorageKey { get; set; } = string.Empty;

    // Geçerlilik bitişi (sağlık raporunda). Listede "Sağlık raporu 12 günde bitiyor" uyarısı buradan çıkar.
    public DateOnly? ExpiresOn { get; set; }

    // Güncel belge mi? Yenisi yüklenince eskisi false olur ve "geçmiş"te görünür.
    public bool IsCurrent { get; set; } = true;

    // Kim yükledi? (Müdür ya da İK). İşlem kaydı ve "son değişiklik" bilgisi için.
    public Guid UploadedById { get; set; }
    public AppUser UploadedBy { get; set; } = null!;
}