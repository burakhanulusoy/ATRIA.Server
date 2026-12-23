using ATRIA.Application.Features.Verification.Models;

namespace ATRIA.Application.Features.MyProfile.Helpers;

// Yedek kod ekranlarının metinleri (yönetim paneli "siz" diliyle).
public static class BackupCodeMessages
{
    public const string SessionExpired = "Oturumunuz sona erdi. Lütfen tekrar giriş yapın.";
    public const string AlreadyCreated = "Yedek kodlarınız zaten var. Yenilemek için şifrenizi girin.";
    public const string BatchNotFound = "Bu kodlar artık geçerli değil. Kodları yeniden oluşturun.";
    public const string WrongPassword = "Şifreniz hatalı.";
    public const string Locked = "Çok fazla hatalı deneme yapıldı. Lütfen 15 dakika sonra tekrar deneyin.";
    public const string NoPhone = "Hesabınızda kayıtlı cep telefonu yok.";

    public static string ForSend(CodeSendResult result)
    {
        switch (result.Status)
        {
            case CodeSendStatus.TooSoon:
                return $"Yeni kodu {result.RetryAfterSeconds} saniye sonra isteyebilirsiniz.";
            case CodeSendStatus.LimitReached:
                return "SMS hakkınız şimdilik doldu. Lütfen daha sonra tekrar deneyin.";
            default:
                return "Kod gönderilemedi. Lütfen biraz sonra tekrar deneyin.";
        }
    }
}