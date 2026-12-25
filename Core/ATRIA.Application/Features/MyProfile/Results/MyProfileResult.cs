using ATRIA.Application.Features.People.Results;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.MyProfile.Results;

// Profilim sayfası (onaylı Profile tasarımı). Şirketsiz hesapta (uygulama sahibi) Personal, Work, Documents ve HrChange boş.
// Zamanlar UTC. Kararlar: proje notları, "Profilim P9 kararları (19 Aralık 2026)".
public record MyProfileResult(
    ProfileHeaderResult Header,
    ProfileSecurityResult Security,
    ProfilePersonalResult? Personal,
    ProfileWorkResult? Work,
    EmployeeDocumentsResult? Documents,          // İK'nın kişi sayfasındaki listeyle aynı
    ProfileNotificationSettings Notifications,
    ProfileKvkkResult Kvkk,
    ProfileHrChangeResult? HrChange);            // Son 7 günde İK telefonunu ya da e-postanı değiştirdiyse bant

// Üst kart: fotoğraf, ad, ünvan
public record ProfileHeaderResult(
    Guid Id,
    string FullName,
    string Title,
    string? ProfilePhotoUrl,
    string? CompanyName,
    bool CanChangePhoto);                        // Şirketsiz hesapta false (fotoğraf şirketin deposunda)

// Hesap güvenliği bölümü
public record ProfileSecurityResult(
    string? LoginName,                           // "ahmet.yilmaz" (değişmez)
    DateTime? PasswordChangedAt,                 // "Son değişiklik 22 Kasım"; hiç değişmediyse null
    string? Email,                               // Kişinin kendi adresi: tam
    string MaskedPhone,                          // "0532 *** ** 41"; telefon yoksa boş
    DateTime? EmailChangeAvailableAt,            // 24 saat kuralı işliyorsa düğme bu zamana kadar pasif; yoksa null
    DateTime? PhoneChangeAvailableAt,
    string? PendingMaskedPhone,                  // Müdürde: İK'nın yazdığı, bekleyen yeni numara; yoksa null
    DateTime? PendingPhoneEffectiveAt,           // Bekleyen numaranın geçerli olacağı an (UTC)
    string? PendingPhoneActorName,               // Bekleyen numarayı yazan: "Gül Kara"
    string? PendingPhoneActorRoleText);          // "İnsan Kaynakları"

// Kişisel bilgiler (sadece görüntüleme; İK yönetir). Adres ve acil durum telefonu gösterilmez.
public record ProfilePersonalResult(
    string MaskedNationalId,                     // "*******8204"; yoksa boş
    DateOnly? BirthDate,
    string? EmergencyContactName,
    EmergencyContactRelation? EmergencyContactRelation);

// İş bilgileri (sadece görüntüleme)
public record ProfileWorkResult(
    string? DepartmentName,
    int? Floor,
    string Title,
    string? ManagerName,                         // Departman yöneticisi; kişi kendisi yöneticiyse null
    DateOnly? StartDate,
    ContractType? ContractType,
    WorkType? WorkType,
    DateOnly? ContractEndDate,
    int? AnnualLeaveDays);

// Bildirimler bölümü: beş anahtar
public record ProfileNotificationSettings(
    bool MessageSoundEnabled,
    bool MeetingAlertsEnabled,
    bool MuteDuringMeetings,
    bool DesktopNotificationsEnabled,
    bool NotificationSoundEnabled);

// "KVKK aydınlatma metnini 14 Şubat 2024, 09:12'de onayladın"
public record ProfileKvkkResult(
    DateTime? AcceptedAt,                        // En son onaylanan sürümün onay zamanı
    int? AcceptedVersion,
    int CurrentVersion);

// "İK telefon numaranı değiştirdi" bandı
public record ProfileHrChangeResult(
    string ChangedField,                         // "PhoneNumber" ya da "Email"
    string ActorName,                            // "Gül Kara"
    string ActorRoleText,                        // "İnsan Kaynakları"
    DateTime ChangedAt);