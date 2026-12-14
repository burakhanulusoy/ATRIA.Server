using ATRIA.Domain.Enums;

namespace ATRIA.Application.Contracts.Persistence.Models;

// Süren toplantılar listesinin bir satırı (görünürlük kuralı sorguda uygulanmış hâliyle)
public record LiveMeetingRow(
    Guid Id,
    string Title,
    MeetingType Type,
    string? DepartmentName,
    Guid OwnerId,
    string OwnerFirstName,
    string OwnerLastName,
    DateTime StartedAt,
    int Capacity,
    int ConnectedCount,                        // Şu an odaya bağlı kişi sayısı
      MeetingParticipantStatus? MyStatus,        // Listeyi isteyen kişinin bu toplantıdaki durumu (yoksa null)
    DateTime? EmptySince);                     // Odada kimse yoksa: son kişinin çıktığı an (5 dakika sonra kapanır)

// Toplantının bir katılımcısı + kişinin kısa bilgisi (katılımcılar, davetliler, bekleme odası)
public record MeetingParticipantRow(
    Guid UserId,
    string FirstName,
    string LastName,
    string Title,
    string? ProfilePhotoPath,
    MeetingParticipantStatus Status,
    bool IsConnected);


// Toplantı içi sohbetin bir mesajı + gönderenin adı
public record MeetingMessageRow(
    Guid Id,
    Guid SenderId,
    string SenderFirstName,
    string SenderLastName,
    string Content,
    DateTime CreatedAt);



// Süren bir toplantının kimliği ve şirketi (temizlik işi için)
public record LiveMeetingRef(Guid MeetingId, Guid CompanyId, DateTime StartedAt);



// Toplantının görev listesindeki bir görev (açık olanlar: bekleyen, kabul edilen, reddedilen) + kişinin adı.
// Ret gerekçesi ve iptal isteği burada ham hâlde; kimin göreceğine MeetingTaskRules.ToResult karar verir.
public record MeetingTaskRow(
    Guid Id,
    Guid AssigneeId,
    string AssigneeFirstName,
    string AssigneeLastName,
    string Title,
    string? Note,
    DateOnly DueDate,
    MeetingTaskState State,
    string? RejectionReason,
    string? CancelRequestReason);




// ---------- GEÇMİŞ VE TUTANAK ----------

// Biten toplantılarda kişinin neyi göreceği (MeetingHistoryPolicy.ToScope üretir; SQL karşılığı MeetingReadService'te)
//   SeesAll: müdür ve İK (bütün toplantılar). IncludesSecret: sadece müdür.
//   Diğerleri: katıldıkları + yöneticisi oldukları departmanın departman toplantıları.
public record MeetingHistoryScope(Guid UserId, bool SeesAll, bool IncludesSecret, Guid? ManagedDepartmentId);

// Geçmiş listesinin filtresi. Tarihler Türkiye gününe göre UTC'ye çevrilmiş: başlangıcı [FromUtc, ToUtc) aralığında olanlar.
public record MeetingHistoryFilter(DateTime FromUtc, DateTime ToUtc, MeetingType? Type, Guid? DepartmentId, string? Search);

// Geçmiş listesinin ve Excel'deki "Toplantılar" sayfasının bir satırı
public record MeetingHistoryRow(
    Guid Id,
    string Title,
    MeetingType Type,
    string? DepartmentName,
    string CreatedByFirstName,
    string CreatedByLastName,
    DateTime StartedAt,
    DateTime? EndedAt,
    MeetingEndReason? EndReason,
    int AttendeeCount,                         // Odaya en az bir kez giren kişi sayısı
    int TaskCount);                            // Kişilere düşen görev sayısı (kaldırılan ve iptal olanlar hariç)

// Tutanaktaki bir katılımcı satırı (davet edilip gelmeyenler dahil; kim nereye düşer MeetingMinutesBuilder'da)
public record MeetingMinutesParticipantRow(
    Guid UserId,
    string FirstName,
    string LastName,
    string Title,
    MeetingParticipantStatus Status,
    Guid? InvitedById,
    DateTime? FirstJoinedAt,
    int ConnectedSeconds);

// Tutanaktaki bir görev: kaldırılan ve iptal olanlar dahil BÜTÜN görevler, verilme sırasıyla
public record MeetingMinutesTaskRow(
    Guid Id,
    string Title,
    string? Note,
    Guid AssigneeId,
    string AssigneeFirstName,
    string AssigneeLastName,
    DateOnly DueDate,
    MeetingTaskState State,
    WorkTaskStatus Status,
    DateTime? ReleasedAt,                      // Doluysa kişiye düştü: Status geçerli
    DateTime? CompletedAt);

// Görev geçmişinin bir olayı (kim, ne zaman, ne yaptı, gerekçe)
public record WorkTaskHistoryRow(
    Guid WorkTaskId,
    WorkTaskAction Action,
    Guid? ActorId,
    string ActorName,
    string? Note,
    DateTime CreatedAt);

// Excel'deki "Görevler" sayfasının bir satırı (sadece kişiye düşmüş görevler)
public record MeetingTaskExportRow(
    DateTime MeetingStartedAt,
    string MeetingTitle,
    string Title,
    string AssigneeFirstName,
    string AssigneeLastName,
    string? DepartmentName,                    // Görevin sahibinin ŞU ANKİ departmanı
    DateOnly DueDate,
    WorkTaskStatus Status,
    DateTime? CompletedAt);



















