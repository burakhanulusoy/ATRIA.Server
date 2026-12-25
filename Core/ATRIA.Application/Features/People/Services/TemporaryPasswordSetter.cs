using ATRIA.Application.Extensions;
using ATRIA.Application.Features.People.Helpers;
using ATRIA.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.People.Services;

// Açılmış bir hesaba yeni geçici şifre verir: eski şifre çalışmaz olur, kilit açılır.
// Transaction içinde çağrılır: e-posta gönderilemezse eski şifre geri gelir.
public class TemporaryPasswordSetter(UserManager<AppUser> userManager)
{
    // Dönüş: e-postayla gidecek şifre. Hiçbir yere kaydedilmez, loga yazılmaz.
    public async Task<string> SetAsync(AppUser user)
    {
        string temporaryPassword = TemporaryPasswordGenerator.Create();

        (await userManager.RemovePasswordAsync(user)).EnsureSucceeded();
        (await userManager.AddPasswordAsync(user, temporaryPassword)).EnsureSucceeded();

        // Yanlış denemelerden dolayı kilitlendiyse kilidi aç, sayacı sıfırla
        (await userManager.SetLockoutEndDateAsync(user, null)).EnsureSucceeded();
        (await userManager.ResetAccessFailedCountAsync(user)).EnsureSucceeded();

        return temporaryPassword;
    }
}