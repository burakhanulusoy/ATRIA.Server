namespace ATRIA.Application.Features.MyProfile.Results;

// Kod gönderildi: "0532 *** ** 67 numarasına kod gönderdik", 3 dakikalık süre ve "Yeniden gönder" geri sayımı (UTC)
public record PasswordChangeCodeResult(string MaskedPhone, DateTime ExpiresAt, DateTime ResendAvailableAt);