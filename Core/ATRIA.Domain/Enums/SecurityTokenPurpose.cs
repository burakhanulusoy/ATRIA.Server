namespace ATRIA.Domain.Enums;

// Tek kullanımlık güvenlik biletinin amacı. Veritabanında metin olarak tutulur.
public enum SecurityTokenPurpose
{
    PasswordReset = 1,              // P4 Şifremi unuttum: kod doğrulandıktan sonra 10 dakikalık yeni şifre bileti
    SuspiciousActivityReport = 2,   // P8 "Bu işlemi ben yapmadım" bağlantısı (7 gün)
    LoginChallenge = 3              // İki adımlı giriş: şifre doğru, kod bekleniyor (10 dakika)
}