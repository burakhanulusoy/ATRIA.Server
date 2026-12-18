using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Domain.Entities;

namespace ATRIA.Application.Features.People.Helpers;

// Kişisel bilgilerin işlem kaydı için anlık hali. Değişiklikten önce ve sonra alınır, farkı AuditChangeList'e yazılır.
// KVKK: ad ve soyad dışındaki alanlarda değer yazılmaz, sadece "Telefon değişti" (proje notları, 3a kararları).
public record PersonalInfoSnapshot(
    string FirstName,
    string LastName,
    string? Email,
    string? PhoneNumber,
    string? NationalId,
    DateOnly? BirthDate,
    string? Address,
    string? EmergencyContactName,
    string? EmergencyContactRelation,
    string? EmergencyContactPhone)
{
    public static PersonalInfoSnapshot Take(AppUser user, EmployeeProfile profile)
    {
        return new PersonalInfoSnapshot(
            user.FirstName,
            user.LastName,
            user.Email,
            user.PhoneNumber,
            profile.NationalId,
            profile.BirthDate,
            profile.Address,
            profile.EmergencyContactName,
            profile.EmergencyContactRelation?.ToString(),
            profile.EmergencyContactPhone);
    }

    // includeContactFields false: e-posta ve telefon atlanır. Açılmış hesapta bu ikisi ayrı güvenlik kaydına yazılır
    // (account.email_changed, account.phone_changed); aynı değişiklik iki kez kaydedilmesin.
    public void TrackChangesTo(PersonalInfoSnapshot after, AuditChangeList changes, bool includeContactFields = true)
    {
        changes.Track("Ad", FirstName, after.FirstName);
        changes.Track("Soyad", LastName, after.LastName);

        if (includeContactFields)
        {
            changes.TrackHidden("E-posta", Email, after.Email);
            changes.TrackHidden("Telefon", PhoneNumber, after.PhoneNumber);
        }

        changes.TrackHidden("T.C. kimlik no", NationalId, after.NationalId);
        changes.TrackHidden("Doğum tarihi", AuditValueFormat.Date(BirthDate), AuditValueFormat.Date(after.BirthDate));
        changes.TrackHidden("Adres", Address, after.Address);
        changes.TrackHidden("Acil durum kişisi", EmergencyContactName, after.EmergencyContactName);
        changes.TrackHidden("Acil durum kişisinin yakınlığı", EmergencyContactRelation, after.EmergencyContactRelation);
        changes.TrackHidden("Acil durum telefonu", EmergencyContactPhone, after.EmergencyContactPhone);
    }
}