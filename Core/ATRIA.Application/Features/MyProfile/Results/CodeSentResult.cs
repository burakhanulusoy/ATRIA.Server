namespace ATRIA.Application.Features.MyProfile.Results;

// Kod gönderildi (E-postayı değiştir, Telefonu değiştir): kodun gittiği yer maskeli ("0532 *** ** 67" ya da "a.***@abc.com"),
// 3 dakikalık süre ve "Kodu tekrar gönder" geri sayımı (UTC)
public record CodeSentResult(string MaskedDestination, DateTime ExpiresAt, DateTime ResendAvailableAt);