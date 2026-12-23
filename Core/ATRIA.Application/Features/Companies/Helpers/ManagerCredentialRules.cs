using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Companies.Helpers;

// Uygulama sahibi müdüre ne zaman giriş bilgisi gönderebilir? Şirket ayrıntısı ve gönderme aynı kuralı kullanır.
// Müdürün geçici şifresini şirketten kimse gönderemez (ResendTemporaryPasswordHandler).
public static class ManagerCredentialRules
{
    public static bool CanSend(CompanyStatus companyStatus, AccountStatus managerStatus, bool managerSecured)
    {
        return companyStatus != CompanyStatus.Suspended
            && (managerSecured || managerStatus == AccountStatus.PendingFirstLogin);
    }

    // Yeni kurulan şirkette sorulmaz: müdürün bilgilerini zaten uygulama sahibi yazdı
    public static bool RequiresIdentityCheck(CompanyStatus companyStatus, bool managerSecured)
    {
        return managerSecured || companyStatus != CompanyStatus.Setup;
    }
}