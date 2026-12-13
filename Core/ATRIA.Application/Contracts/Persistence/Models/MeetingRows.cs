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
    MeetingParticipantStatus? MyStatus);       // Listeyi isteyen kişinin bu toplantıdaki durumu (yoksa null)

// Toplantının bir katılımcısı + kişinin kısa bilgisi (katılımcılar, davetliler, bekleme odası)
public record MeetingParticipantRow(
    Guid UserId,
    string FirstName,
    string LastName,
    string Title,
    string? ProfilePhotoPath,
    MeetingParticipantStatus Status,
    bool IsConnected);