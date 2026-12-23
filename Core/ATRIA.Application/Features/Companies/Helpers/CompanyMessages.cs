namespace ATRIA.Application.Features.Companies.Helpers;

// Şirketler ekranının (O2) ortak mesajları
public static class CompanyMessages
{
    public const string NotFound = "Şirket bulunamadı.";
    public const string AlreadySuspended = "Şirket zaten askıya alınmış.";
    public const string NotSuspended = "Şirket askıda değil.";
    public const string RenewFirst = "Aboneliğin ek süresi de bitmiş. Önce abonelik bitiş tarihini ileri alın.";
    public const string ManagerNotFound = "Şirketin müdürü bulunamadı.";
    public const string ManagerActive = "Müdür ilk girişini yaptı ve hesabı açık. Şifresini unuttuysa giriş ekranındaki \"Şifremi unuttum\"u kullanır.";
    public const string CompanySuspended = "Şirket askıda. Müdüre giriş bilgisi göndermek için önce şirketi askıdan çıkarın.";
    public const string IdentityNotVerified = "Hesabı açmadan önce müdürle görüşüp kimliğini doğrulayın.";
    public const string EmailTaken = "Bu e-posta adresi başka bir hesapta kullanılıyor.";

    public static string UserLimitBelowSeats(int seatCount)
    {
        return $"Kişi sınırı şirketteki kişi sayısından ({seatCount}) az olamaz.";
    }
}