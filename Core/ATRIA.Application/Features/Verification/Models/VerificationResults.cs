namespace ATRIA.Application.Features.Verification.Models;

// Kod gönderiminin sonucu. Ekran mesajını her ekran kendi dilinde yazar (P4 "siz", Profilim "sen").
public enum CodeSendStatus
{
    Sent = 1,           // Gönderildi
    TooSoon = 2,        // 60 saniye dolmadı (RetryAfterSeconds kadar bekle)
    LimitReached = 3,   // Hesabın saatlik ya da günlük SMS sınırı doldu
    SendFailed = 4      // SMS sağlayıcısı kodu gönderemedi
}

public record CodeSendResult(
    CodeSendStatus Status,
    DateTime? ExpiresAt = null,             // Gönderildiyse: kodun bitiş zamanı (UTC)
    DateTime? ResendAvailableAt = null,     // Gönderildiyse: "Yeniden gönder"in açılacağı an (UTC)
    int? RetryAfterSeconds = null)          // TooSoon: kalan saniye
{
    public bool Succeeded => Status == CodeSendStatus.Sent;
}
// Kişinin elindeki geçerli kod: bitişi ve yeni kodun istenebileceği an (UTC)
public record OpenCode(DateTime ExpiresAt, DateTime ResendAvailableAt);

// Kod doğrulamanın sonucu
public enum CodeVerifyStatus
{
    Verified = 1,           // Doğru; kod kullanıldı olarak işaretlendi
    WrongCode = 2,          // Yanlış (RemainingAttempts hak kaldı)
    Expired = 3,            // 3 dakika doldu
    AttemptsExhausted = 4,  // 5 hak bitti; yeni kod istenmeli
    NotFound = 5            // Bu amaçla açık kod yok (hiç istenmemiş ya da kullanılmış)
}

public record CodeVerifyResult(CodeVerifyStatus Status, int RemainingAttempts = 0)
{
    public bool Succeeded => Status == CodeVerifyStatus.Verified;
}