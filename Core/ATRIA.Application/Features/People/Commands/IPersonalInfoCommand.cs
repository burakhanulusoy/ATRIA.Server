using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.People.Commands;

// "Kişisel bilgiler" sayfasının alanları. Oluşturma ve güncelleme komutları AYNI alanlara sahip.
// Bu arayüz sayesinde doğrulama kurallarını bir kez yazıp ikisinde de kullanıyoruz (PersonalInfoValidator).
public interface IPersonalInfoCommand
{
    string FirstName { get; }
    string LastName { get; }
    string Email { get; }                     // İş e-postası: geçici şifre bu adrese gider
    string? PhoneNumber { get; }              // "+905321234567"
    string? NationalId { get; }               // T.C. kimlik no (11 hane)
    DateOnly? BirthDate { get; }
    string? Address { get; }
    string? EmergencyContactName { get; }
    EmergencyContactRelation? EmergencyContactRelation { get; }
    string? EmergencyContactPhone { get; }
}