using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Verification.Services;

// Doğrulama kodu kuralları tek yerde. Kararlar: proje notları, "Profilim kararları (17 Aralık 2026)" ve
// "Profilim P3 kararları" ve "Profilim P6 kararları (18 Aralık 2026)".
public static class VerificationRules
{
    public static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(3);    // Kod 3 dakika geçerli
    public const int MaxAttempts = 5;                                          // 5 yanlışta kod geçersiz
    public static readonly TimeSpan ResendInterval = TimeSpan.FromSeconds(60); // Aynı amaçla yeni kod en erken 60 saniye sonra

    public const int HourlySmsLimit = 5;                                       // Hesap başına saatte (bütün amaçlar)
    public const int DailySmsLimit = 10;                                       // Hesap başına 24 saatte

    public const int HourlyEmailLimit = 5;                                     // E-posta kanalı ayrı sayılır: hesap başına saatte
    public const int DailyEmailLimit = 10;                                     // ve 24 saatte

    public static readonly TimeSpan PumpingWindow = TimeSpan.FromMinutes(10);  // Aynı IP'den...
    public const int PumpingAccountLimit = 3;                                  // ...bu kadar ya da daha çok farklı hesap: Kritik uyarı

    public const int RetentionDays = 7;                                        // Gece işi bundan eski kodları siler


    public static VerificationChannel ChannelFor(VerificationPurpose purpose)
    {
        return purpose is VerificationPurpose.PhoneChangeEmail or VerificationPurpose.EmailChangeNewEmail or VerificationPurpose.LoginEmail
            ? VerificationChannel.Email
            : VerificationChannel.Sms;
    }

    // Giriş kodu şifre doğrulandıktan sonra gider. Aynı ofisten (tek IP) sabah herkes giriş yapar: SMS tüketme saldırısı sayılmaz.
    public static bool IsLogin(VerificationPurpose purpose)
    {
        return purpose is VerificationPurpose.LoginSms or VerificationPurpose.LoginEmail;
    }

}