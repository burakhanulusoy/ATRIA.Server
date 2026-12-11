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
    public string? ProfilePhotoUrl { get; set; }            // Sihirbazdaki fotoğraf alanında gösterilir
    public AccountStatus Status { get; set; }               // Draft ise Angular "Taslak" rozeti gösterir
    public DateTime LastSavedAt { get; set; }               // Tasarımdaki "Son taslak kaydı: bugün 21:40"

    public string? NationalId { get; set; }
    public DateOnly? BirthDate { get; set; }
    public string? Address { get; set; }
    public string? EmergencyContactName { get; set; }
    public EmergencyContactRelation? EmergencyContactRelation { get; set; }
    public string? EmergencyContactPhone { get; set; }
}