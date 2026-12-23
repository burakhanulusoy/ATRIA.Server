using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.People.Results;

// Bilgiler İKİ tablodan gelir: ad, e-posta ve telefon Users'ta; kimlik no, adres ve acil kişi EmployeeProfiles'ta.
// Bu yüzden record değil, { get; set; } özellikli bir sınıf: AutoMapper önce kullanıcıdan doldurur,
// sonra AYNI nesnenin üstüne profilden doldurur.
public class PersonalInfoResult
{
    public Guid Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }

    // Müdürün 24 saat sonra geçerli olacak yeni numarası; yoksa ikisi de null (AutoMapper kullanıcıdan doldurur)
    public string? PendingPhoneNumber { get; set; }
    public DateTime? PendingPhoneEffectiveAt { get; set; }   // UTC
    public string? ProfilePhotoUrl { get; set; }            // Sihirbazdaki fotoğraf alanında gösterilir
    public AccountStatus Status { get; set; }               // Draft ise Angular "Taslak" rozeti gösterir
    public DateTime LastSavedAt { get; set; }               // Tasarımdaki "Son taslak kaydı: bugün 21:40"

    public string? NationalId { get; set; }
    public DateOnly? BirthDate { get; set; }
    public string? Address { get; set; }
    public string? EmergencyContactName { get; set; }
    public EmergencyContactRelation? EmergencyContactRelation { get; set; }
    public string? EmergencyContactPhone { get; set; }

    // Hesap güvenliğe alındıysa kişi sayfasının üstündeki bant (Profilim P8); değilse null
    public SecuredAccountInfo? Secured { get; set; }
}

// "Ahmet Yılmaz hesabını güvenliğe aldı · 18 Aralık 2026, 14:32 · Bildirim K-2026-018502 · "Şifreniz değiştirildi" e-postasından"
// "İşlem kaydında gör" (sadece müdür): GET /api/audit-logs?search=<ReportNumber>
public record SecuredAccountInfo(
    DateTime At,                  // UTC
    string? ReportNumber,         // "K-2026-018502"; kayıt bulunamazsa (saklama süresi dolduysa) null
    string? SourceTitle,          // Bağlantının geldiği e-posta: "Şifreniz değiştirildi"
    bool OpenedByPlatform);       // Müdür hesabı: "Geçici şifre gönder" yok, telefon ve e-posta kilitli; hesabı Atria açar