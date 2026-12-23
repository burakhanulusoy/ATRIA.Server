namespace ATRIA.Domain.Enums;

// Doğrulama kodunun amacı. Bir amacın kodu başka amaçta geçmez (şifre sıfırlama kodu e-posta değiştirmede kullanılamaz).
// Veritabanında metin olarak tutulur.
public enum VerificationPurpose
{
    PasswordReset = 1,          // P4 Şifremi unuttum (SMS)
    PasswordChange = 2,         // P5 Şifreyi değiştir (SMS)
    EmailChange = 3,            // P6 E-postayı değiştir (SMS)
    PhoneChangeEmail = 4,       // P7 Telefonu değiştir, 1. kod: e-postaya (eski kanal)
    PhoneChangeNewPhone = 5,    // P7 Telefonu değiştir, 2. kod: yeni numaraya (SMS)
    EmailChangeNewEmail = 6,    // P6 E-postayı değiştir, 2. kod: yeni adrese (e-posta)
    LoginSms = 7,               // İki adımlı giriş: kayıtlı telefona (SMS)
    LoginEmail = 8,             // İki adımlı giriş: SMS gelmezse kayıtlı adrese (e-posta)
    BackupCodeRenewal = 9,      // Uygulama sahibinin yedek kodlarını yenilemesi (SMS)
    AiApiKeyChange = 10         // Uygulama sahibinin yapay zekâ anahtarını değiştirmesi (SMS)
}