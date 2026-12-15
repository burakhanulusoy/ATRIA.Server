using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Auth.Results;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Auth.Helpers;

// Kullanıcının GÜNCEL durumuna göre token üretip LoginResult'ı hazırlar.
// Giriş, KVKK onayı ve şifre belirleme handler'ları bunu kullanır.
// Durum değiştikçe (KVKK onaylandı, şifre belirlendi) yeni token da buna göre değişir:
// adımlar bitince "setupRequired" işareti olmayan tam token üretilir.
public static class LoginResultBuilder
{
    public static async Task<LoginResult> BuildAsync(
        AppUser user,
        UserManager<AppUser> userManager,
        IJwtService jwtService,
        IRepository<Company> companyRepository,
        IImageStorage imageStorage)
    {
        IList<string> roles = await userManager.GetRolesAsync(user);
        JwtToken token = jwtService.CreateToken(user, roles);

        // Şirket adı (ekranın üst köşesi). Uygulama sahibinin şirketi yok.
        string? companyName = null;
        if (user.CompanyId != null)
        {
            Company? company = await companyRepository.GetByIdAsync(user.CompanyId.Value);
            companyName = company?.Name;
        }

        return new LoginResult
        {
            AccessToken = token.Value,
            ExpiresAt = token.ExpiresAt,
            FullName = user.FullName,
            Title = user.Title,
            ProfilePhotoUrl = imageStorage.GetProfilePhotoUrl(user.ProfilePhotoPath),   // Yol -> 2 saatlik imzalı adres
            CompanyName = companyName,
            Roles = roles.ToList(),
            RequiresPasswordChange = user.Status == AccountStatus.PendingFirstLogin,
            RequiresKvkkConsent = !KvkkNotice.IsAcceptedBy(user),
            KvkkNoticeVersion = KvkkNotice.CurrentVersion,
            IsKvkkNoticeUpdated = user.KvkkAcceptedAt != null && !KvkkNotice.IsAcceptedBy(user)
        };
    }
}