namespace ATRIA.Application.Options;

// Secrets.json'daki "VerificationCodes". HmacKey: Base64, en az 32 bayt (HMAC-SHA256 anahtarı).
// Anahtar yoksa ya da kısaysa uygulama açılmaz (Application ServiceRegistration).
public class VerificationCodeOptions
{
    public const string SectionName = "VerificationCodes";

    public const int MinimumKeyBytes = 32;

    public string HmacKey { get; set; } = string.Empty;
}