using ATRIA.Domain.Entities.Common;
using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Entities;

// Çalışanın kişisel ve iş bilgileri (özlük bilgileri). AppUser'a BİRE BİR bağlı.
// Neden AppUser'da değil? Girişte bunlara gerek yok; hassas veriler (T.C. no, adres) ayrı tabloda durunca
// kimin gördüğünü kontrol etmek ve korumak kolaylaşır.
//
// Ad, soyad, telefon, e-posta, fotoğraf, departman, ünvan ve rol AppUser'da (giriş ve ekranlarda her yerde lazım).
//
// ALANLARIN ÇOĞU BOŞ OLABİLİR (?): İK formu taslak olarak YARIM kaydedebilir.
// "Hepsi dolu mu?" kontrolü "Kişiyi ekle ve e-posta gönder" anında yapılır.
public class EmployeeProfile : CompanyEntity
{
    // Profilin sahibi (bire bir)
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;

    // ---------- 1. ADIM: KİŞİSEL BİLGİLER ----------

    public string? NationalId { get; set; }   // T.C. kimlik no (11 hane, algoritma kontrolü validator'da)
    public DateOnly? BirthDate { get; set; }
    public string? Address { get; set; }

    // Acil durumda aranacak kişi
    public string? EmergencyContactName { get; set; }
    public EmergencyContactRelation? EmergencyContactRelation { get; set; }
    public string? EmergencyContactPhone { get; set; }

    // ---------- 2. ADIM: İŞ BİLGİLERİ ----------

    public DateOnly? StartDate { get; set; }            // İşe başlama tarihi
    public WorkType? WorkType { get; set; }             // Tam / yarı zamanlı
    public ContractType? ContractType { get; set; }     // Belirsiz / belirli süreli
    public DateOnly? ContractEndDate { get; set; }      // Sadece belirli süreli sözleşmede (bitmeden İK'ya hatırlatma)

    // Yıllık izin hakkı (iş günü). Oluşturulurken şirketin varsayılanından (30) gelir; İK kişiye özel değiştirebilir.
    public int AnnualLeaveDays { get; set; }
}