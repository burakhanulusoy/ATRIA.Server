using ATRIA.Application.Features.Verification.Models;

namespace ATRIA.Application.Features.MyProfile.Helpers;

// Profilim pencerelerinin mesajları ("sen" dili). Kod mesajları P6 ve P7'de de kullanılır.
// Kararlar: proje notları, "Profilim P5 kararları" ve "Profilim P6 kararları (18 Aralık 2026)".
public static class ProfileMessages
{
    public const string WrongCurrentPassword = "Mevcut şifren hatalı.";
    public const string Locked = "Çok fazla hatalı deneme yapıldı. 15 dakika sonra tekrar dene.";
    public const string NoPhone = "Hesabında kayıtlı cep telefonu yok. Şirketinin İK birimine başvur.";
    public const string SameAsCurrent = "Yeni şifren şu anki şifrenden farklı olmalı.";

    // E-postayı değiştir (P6)
    public const string EmailTaken = "Bu e-posta adresi başka bir hesapta kullanılıyor.";
    public const string EmailSameAsCurrent = "Yeni adres şu anki adresinden farklı olmalı.";
    public const string EmailInvalid = "Geçerli bir e-posta adresi yaz.";
    public const string EmailCodeMissing = "Bu adrese gönderilmiş açık bir kod yok. Baştan başla.";

    public static string EmailCooldown(string availableAt)
    {
        return $"Telefonunu yakın zamanda değiştirdin. E-postanı şu tarihten sonra değiştirebilirsin: {availableAt}.";
    }

    // Kod gönderilemediyse ekrana yazılacak mesaj
    public static string ForSend(CodeSendResult result)
    {
        return result.Status switch
        {
            CodeSendStatus.TooSoon => $"Yeni kodu {result.RetryAfterSeconds} saniye sonra isteyebilirsin.",
            CodeSendStatus.LimitReached => "Bugün çok fazla kod istendi. Daha sonra tekrar dene.",
            _ => "Kod gönderilemedi. Biraz sonra tekrar dene."
        };
    }

    // Kod doğrulanamadıysa ekrana yazılacak mesaj (giriş yapılmış: kalan hak gösterilir)
    public static string ForVerify(CodeVerifyResult result)
    {
        return result.Status switch
        {
            CodeVerifyStatus.WrongCode => $"Kod hatalı. {result.RemainingAttempts} hakkın kaldı.",
            CodeVerifyStatus.Expired => "Kodun süresi doldu. Yeni kod iste.",
            CodeVerifyStatus.AttemptsExhausted => "Çok fazla hatalı deneme. Yeni kod iste.",
            _ => "Kodun geçerliliği kalmadı. Yeni kod iste."
        };
    }
}