using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Auth.Helpers;
using ATRIA.Application.Features.Auth.Models;
using ATRIA.Application.Features.Auth.Services;
using ATRIA.Application.Features.MyProfile.Helpers;
using ATRIA.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.MyProfile.Services;

// Profilim'deki "mevcut şifre" kontrolü (Şifreyi değiştir P5, E-postayı değiştir P6, Telefonu değiştir P7).
// Yanlış şifre girişteki gibi hatalı deneme sayılır: 5'te hesap 15 dakika kilitlenir, kayda yazılır, kilit e-postası gider
// (açık bırakılmış bir bilgisayarda şifre denenmesin diye). Doğru şifre sayacı sıfırlar.
// Kararlar: proje notları, "Profilim P5 kararları (18 Aralık 2026)".
public class CurrentPasswordChecker(
    UserManager<AppUser> userManager,
    IRepository<Company> companyRepository,
    LoginAuditService loginAudit)
{
    // Doğruysa null; değilse ekrana yazılacak mesaj ("Mevcut şifren hatalı." ya da kilit mesajı)
    public async Task<string?> CheckAsync(AppUser user, string currentPassword, CancellationToken cancellationToken)
    {
        if (await userManager.IsLockedOutAsync(user))
        {
            return ProfileMessages.Locked;
        }

        if (!await userManager.CheckPasswordAsync(user, currentPassword))
        {
            await userManager.AccessFailedAsync(user);
            bool lockedNow = await userManager.IsLockedOutAsync(user);

            await loginAudit.RecordFailedAsync(new LoginFailure
            {
                Reason = LoginFailureReasons.WrongCurrentPassword,
                User = user,
                Company = user.CompanyId is Guid companyId ? await companyRepository.GetByIdAsync(companyId) : null,
                LockedNow = lockedNow
            }, cancellationToken);

            return lockedNow ? ProfileMessages.Locked : ProfileMessages.WrongCurrentPassword;
        }

        if (user.AccessFailedCount > 0)
        {
            await userManager.ResetAccessFailedCountAsync(user);
        }

        return null;
    }
}