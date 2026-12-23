using ATRIA.Application.Features.Auth.Results;
using ATRIA.Application.Features.Verification.Models;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Auth.Helpers;

// Girişin kod adımındaki metinler (giriş ekranları "siz" diliyle).
public static class LoginCodeMessages
{
    public const string TicketExpired = "Giriş süreniz doldu. Güvenliğiniz için şifrenizle yeniden giriş yapın.";
    public const string EmailNotAllowed = "İlk girişte kod sadece cep telefonunuza gönderilir. SMS gelmiyorsa şirketinizin insan kaynakları birimine başvurun.";
    public const string BackupCodeNotAvailable = "Bu hesapta yedek kod kullanılamaz.";
    public const string BackupAttemptsExhausted = "Yedek kod 5 kez yanlış girildi. Güvenliğiniz için şifrenizle yeniden giriş yapın.";

    public static string WrongBackupCode(int remainingAttempts)
    {
        return $"Yedek kod hatalı ya da daha önce kullanılmış. {remainingAttempts} deneme hakkınız kaldı.";
    }


    public static string ForStatus(LoginCodeStatus status, VerificationChannel channel, string sentTo, bool canUseEmail)
    {
        bool isSms = channel == VerificationChannel.Sms;

        switch (status)
        {
            case LoginCodeStatus.Sent:
                return isSms
                    ? $"{sentTo} numarasına 6 haneli bir kod gönderdik."
                    : $"{sentTo} adresine yeni bir kod gönderdik. SMS'teki kod artık geçersiz.";

            case LoginCodeStatus.AlreadySent:
                return isSms
                    ? $"{sentTo} numarasına az önce gönderdiğimiz kod hâlâ geçerli."
                    : $"{sentTo} adresine az önce gönderdiğimiz kod hâlâ geçerli.";

            case LoginCodeStatus.TooSoon:
                return "Yeni kod istemek için biraz bekleyin.";

            case LoginCodeStatus.LimitReached:
                if (isSms && canUseEmail)
                {
                    return "SMS hakkınız şimdilik doldu. Kodu e-postayla alabilirsiniz.";
                }

                return "Kod gönderme hakkınız şimdilik doldu. Lütfen daha sonra tekrar deneyin.";

            default:
                return isSms && canUseEmail
                    ? "Kod gönderilemedi. Tekrar deneyin ya da kodu e-postayla alın."
                    : "Kod gönderilemedi. Lütfen biraz sonra tekrar deneyin.";
        }
    }

    // Şifre doğrulandığı için kalan hak gösterilebilir (Şifremi unuttum'da gösterilmiyor)
    public static string ForVerify(CodeVerifyResult result)
    {
        switch (result.Status)
        {
            case CodeVerifyStatus.WrongCode:
                return $"Kod hatalı. {result.RemainingAttempts} deneme hakkınız kaldı.";
            case CodeVerifyStatus.Expired:
                return "Kodun süresi doldu. Yeni bir kod isteyin.";
            case CodeVerifyStatus.AttemptsExhausted:
                return "5 kez yanlış girildi, bu kod artık geçersiz. Yeni bir kod isteyin.";
            default:
                return "Geçerli bir kodunuz yok. Yeni bir kod isteyin.";
        }
    }
}