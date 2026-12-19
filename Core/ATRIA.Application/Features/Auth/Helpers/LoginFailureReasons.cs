namespace ATRIA.Application.Features.Auth.Helpers;

// Başarısız girişin sebebi, işlem kaydında yazdığı haliyle. Kullanıcıya HİÇBİRİ gösterilmez:
// ekranda hep "Şirket kodu, kullanıcı adı ya da şifre hatalı." yazar (kilitli, kapatılmış ve güvenliğe alınmış hesap hariç)
public static class LoginFailureReasons
{
    public const string UnknownCompany = "Şirket kodu bulunamadı";
    public const string CompanySuspended = "Şirket hesabı askıya alınmış";
    public const string UnknownUser = "Kullanıcı adı bulunamadı";
    public const string MissingCompanyCode = "Şirket kodu girilmedi";
    public const string AccountLocked = "Hesap kilitli";
    public const string WrongPassword = "Şifre hatalı";
    public const string AccountClosed = "Hesap kapatılmış";
    public const string AccountDraft = "Hesap henüz açılmamış";
    public const string AccountSecured = "Hesap güvenliğe alınmış";   // "Bu işlemi ben yapmadım" (Profilim P8)


    // Giriş değil: Profilim'de "Şifreyi değiştir"de mevcut şifre yanlış girildi (Profilim P5). Girişle aynı sayaca sayılır.
    public const string WrongCurrentPassword = "Şifre değiştirmede mevcut şifre hatalı";


}