using ATRIA.Domain.Enums;

namespace ATRIA.Application.Contracts.Persistence.Models;

// Kısa kişi kartı (özel sohbet listesi ve başlığı için)
public record UserCardRow(
    Guid Id,
    string FirstName,
    string LastName,
    string Title,
    string? ProfilePhotoPath,
    PresenceStatus ChosenStatus,
    AccountStatus Status);