using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Auth.Results;

// Şifre doğru, kod bekleniyor. Bu cevapta oturum anahtarı YOK; sadece kod ekranının ihtiyacı olanlar var.
// Hem POST /api/auth/login (twoFactor alanında) hem POST /api/auth/login/send-code bunu döner.
public class LoginChallengeResult
{
    public required string LoginTicket { get; init; }           // 2. adımda geri gönderilir (tek kullanımlık)
    public required DateTime TicketExpiresAt { get; init; }     // 10 dakika; dolunca şifre yeniden istenir (UTC)

    public required LoginCodeStatus Status { get; init; }
    public required string Message { get; init; }               // Ekranda gösterilecek cümle

    public required VerificationChannel Channel { get; init; }
    public required string SentTo { get; init; }                // Maskeli: "0533 *** ** 60" ya da "ah***@abcyazilim.com"
    public required int CodeLength { get; init; }
    public DateTime? CodeExpiresAt { get; init; }               // Açık kod varsa bitişi (UTC)
    public DateTime? ResendAvailableAt { get; init; }           // "Tekrar gönder"in açılacağı an (UTC)

    // false → "Kodu e-postayla gönder" gösterilmez (ilk giriş: geçici şifre de aynı posta kutusunda)
    public required bool CanUseEmail { get; init; }
    public string? MaskedEmail { get; init; }


    // true → "Yedek kod kullan" gösterilir (kullanılmamış yedek kodu olan uygulama sahibi)
    public bool CanUseBackupCode { get; set; }
}

public enum LoginCodeStatus
{
    Sent = 1,           // Yeni kod gönderildi
    AlreadySent = 2,    // 60 saniye dolmadan yeniden giriş: az önce gönderilen kod hâlâ geçerli
    TooSoon = 3,        // 60 saniye dolmadı ve açık kod yok (ResendAvailableAt'e kadar bekle)
    LimitReached = 4,   // Saatlik ya da günlük sınır doldu
    SendFailed = 5      // Kod gönderilemedi
}