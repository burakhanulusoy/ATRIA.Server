namespace ATRIA.Application.Contracts.Persistence.Models;

// Aramanın baktığı satır. EncryptedVectors toplantı Id'siyle çözülür.
public record MeetingMemoryRow(Guid MeetingId, DateTime StartedAt, string EncryptedVectors);

// Aranabilir hâle getirilmesi gereken özet
public record MeetingToRemember(Guid CompanyId, Guid MeetingId);