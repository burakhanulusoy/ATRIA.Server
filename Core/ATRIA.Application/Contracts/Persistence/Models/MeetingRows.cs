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



