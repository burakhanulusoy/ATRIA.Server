namespace ATRIA.Application.Features.Companies.Helpers;

// Şirketler ekranının (O2) ortak mesajları
public static class CompanyMessages
{
    public const string NotFound = "Şirket bulunamadı.";
    public const string AlreadySuspended = "Şirket zaten askıya alınmış.";
    public const string NotSuspended = "Şirket askıda değil.";
    public const string RenewFirst = "Aboneliğin ek süresi de bitmiş. Önce abonelik bitiş tarihini ileri alın.";
    public const string NotInSetup = "Müdür ilk girişini yaptı. Geçici şifreyi artık şirketin müdürü ya da İK gönderir.";
    public const string NoPendingManager = "İlk girişini bekleyen müdür bulunamadı.";
    public const string EmailTaken = "Bu e-posta adresi başka bir hesapta kullanılıyor.";

    public static string UserLimitBelowSeats(int seatCount)
    {
        return $"Kişi sınırı şirketteki kişi sayısından ({seatCount}) az olamaz.";
    }
}