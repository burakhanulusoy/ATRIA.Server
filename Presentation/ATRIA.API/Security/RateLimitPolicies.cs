using Microsoft.AspNetCore.RateLimiting;

namespace ATRIA.API.Security;

// İstek sınırı kuralları. Endpoint'ler .RequireRateLimiting(RateLimitPolicies.Login) ile bağlanır;
// kuralı olmayan her endpoint genel sınıra girer. Kararlar: proje notları, "İşlem kaydı 2. adım kararları (17 Aralık 2026)".
public static class RateLimitPolicies
{
    public const string Login = "login";       // POST /api/auth/login
    public const string Auth = "auth";         // POST /api/auth/refresh ve /initial-password
    public const string VerificationCode = "verification-code";   // Doğrulama kodu gönderen uçlar (Profilim P3; P4'ten itibaren)
    public const string SupportForm = "support-form";   // Giriş sayfasındaki destek formu (D2)
    public const string Global = "global";     // Geri kalan bütün API (endpoint'e bağlanmaz, GlobalLimiter)

    public const int LoginPermitLimit = 10;    // IP başına dakikada
    public const int AuthPermitLimit = 20;     // IP başına dakikada
    public const int VerificationCodePermitLimit = 5;   // IP başına dakikada
    public const int SupportFormPermitLimit = 3;        // IP başına dakikada
    public const int GlobalPermitLimit = 300;  // Kişi başına dakikada (giriş yapılmamışsa IP başına)

    public static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    // İsteği hangi kural durdurdu? Kuralı olan endpoint genel sınırın dışında tutulduğu için cevap tektir.
    public static string Find(HttpContext httpContext)
    {
        EnableRateLimitingAttribute? policy = httpContext.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>();
        return policy?.PolicyName ?? Global;
    }

    // İşlem kaydındaki "Kural" satırı
    public static string Describe(string policyName)
    {
        if (policyName == Login)
        {
            return $"Giriş: IP başına dakikada {LoginPermitLimit} istek";
        }

        if (policyName == Auth)
        {
            return $"Oturum yenileme ve ilk şifre: IP başına dakikada {AuthPermitLimit} istek";
        }

        if (policyName == VerificationCode)
        {
            return $"Doğrulama kodu: IP başına dakikada {VerificationCodePermitLimit} istek";
        }

        if (policyName == SupportForm)
        {
            return $"Destek formu: IP başına dakikada {SupportFormPermitLimit} istek";
        }

        return $"Genel: kişi başına dakikada {GlobalPermitLimit} istek";
    }
}