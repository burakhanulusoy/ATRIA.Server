namespace ATRIA.Application.Features.Auth.Results;

// 1. ekranın cevabı: hesap olsun olmasın HEP aynı (hesabın var olup olmadığı belli edilmez).
public record PasswordResetRequestResult(
    string Message,             // "Bu bilgilere ait bir hesap varsa kayıtlı telefonunuza 6 haneli bir kod gönderdik."
    int CodeLength,             // 6
    int CodeLifetimeSeconds,    // 180 (ekrandaki süre)
    int ResendAfterSeconds);    // 60 ("Yeniden gönder" geri sayımı)

// 2. ekranın cevabı: 3. ekranda yeni şifreyle birlikte gönderilecek tek kullanımlık bilet
public record PasswordResetTicketResult(string ResetToken, DateTime ExpiresAt);