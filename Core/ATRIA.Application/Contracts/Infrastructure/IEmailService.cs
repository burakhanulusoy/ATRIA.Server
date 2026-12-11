namespace ATRIA.Application.Contracts.Infrastructure;

// E-posta gönderme. Her e-posta türü için AYRI bir metot var:
// handler'lar HTML yazmaz, sadece "şu kişiye hesap açıldı e-postası gönder" der ve verileri verir.
// Şablonun nasıl göründüğü Infrastructure'ın işi. İleride yeni e-postalar eklenecek
// (doğrulama kodu, şifremi unuttum, belge hatırlatması...).
public interface IEmailService
{
    Task SendAccountCreatedAsync(LoginCredentialsEmail email, CancellationToken cancellationToken = default);
    // "Geçici şifreniz yenilendi": İK geçici şifreyi yeniden gönderdiğinde
    Task SendTemporaryPasswordResetAsync(LoginCredentialsEmail email, CancellationToken cancellationToken = default);
}

// "Atria hesabınız hazır" e-postasının verileri ("Yeni şirket kur" tasarımındaki e-posta).
public record LoginCredentialsEmail(
    string ToEmail,
    string FullName,           // "Oğuz Nalbant"
    string CompanyName,        // "Nova Muhasebe"
    string CompanyCode,        // "NOV-8862"
    string LoginName,          // "oguz.nalbant"
    string TemporaryPassword); // 12 karakter, otomatik üretilmiş