namespace ATRIA.Application.Options;

// appsettings'teki "TwoFactor" bölümü: iki adımlı giriş (şifreden sonra SMS ya da e-posta kodu).
// Sadece geliştirmede kapatılabilir; canlıda false ise uygulama açılmaz (TwoFactorServiceRegistration).
public class TwoFactorOptions
{
    public const string SectionName = "TwoFactor";

    public bool Enabled { get; set; } = true;   // Ayar unutulursa AÇIK sayılır (güvenli taraf)
}