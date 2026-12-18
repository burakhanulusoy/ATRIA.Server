using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Auth.Services;

// Şifremi unuttum: şirket kodu ve kullanıcı adından, KOD GÖNDERİLEBİLECEK hesabı bulur; yoksa null.
// Hesabın neden uygun olmadığı dışarı söylenmez (yok, taslak, kapalı, ilk girişi bekliyor, telefonu yok: hepsi null).
// Hesabı giriş ekranındaki gibi arar (LoginCommandHandler): "ABC-4821:ahmet.yilmaz"; şirket kodu boşsa uygulama sahibi.
// Kararlar: proje notları, "Profilim P4 kararları (18 Aralık 2026)".
public class PasswordResetAccountFinder(
    UserManager<AppUser> userManager,
    IRepository<Company> companyRepository)
{
    public async Task<AppUser?> FindEligibleAsync(string companyCodeInput, string loginNameInput)
    {
        string companyCode = companyCodeInput.Trim().ToUpperInvariant();
        string loginName = loginNameInput.Trim().ToLowerInvariant();

        Company? company = null;
        string userName;

        if (string.IsNullOrEmpty(companyCode))
        {
            userName = loginName;   // Uygulama sahibi
        }
        else
        {
            company = await companyRepository.GetFirstAsync(c => c.Code == companyCode);
            if (company is null || company.Status == CompanyStatus.Suspended)
            {
                return null;
            }

            userName = $"{company.Code}:{loginName}";
        }

        AppUser? user = await userManager.FindByNameAsync(userName);
        if (user is null)
        {
            return null;
        }

        // Şirket kodu olmadan sadece uygulama sahibi (şirketi olmayan) bulunur
        if (company is null && user.CompanyId is not null)
        {
            return null;
        }

        // Sadece aktif hesap (kilitli olsa da): ilk girişi bekleyenin şifresi geçici, İK yeniden gönderir.
        // Güvenliğe alınmış hesap (P8) da yok sayılır: cevap her zamanki gibi, kod gitmez.
        if (user.Status != AccountStatus.Active || user.SecuredAt is not null || string.IsNullOrWhiteSpace(user.PhoneNumber))
        {
            return null;
        }

        return user;
    }
}