namespace ATRIA.Application.Features.MyProfile.Results;

// Profilim > Güvenilen cihazlar listesinin bir satırı (zamanlar UTC)
public record TrustedDeviceResult(
    Guid Id,
    string DeviceName,      // "Chrome · Windows"
    bool IsCurrent,         // "Bu cihaz" etiketi
    DateTime TrustedAt,
    DateTime LastUsedAt,
    DateTime ExpiresAt);