using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Auth.Results;
using ATRIA.Application.Features.Companies.Helpers;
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

        // Şirket adı (ekranın üst köşesi) ve abonelik uyarısı (O2). Uygulama sahibinin şirketi yok.
        Company? company = null;
        if (user.CompanyId != null)
        {
            company = await companyRepository.GetByIdAsync(user.CompanyId.Value);
        }

        return new LoginResult
        {
            AccessToken = token.Value,
            ExpiresAt = token.ExpiresAt,
            FullName = user.FullName,
            Title = user.Title,
            ProfilePhotoUrl = imageStorage.GetProfilePhotoUrl(user.ProfilePhotoPath),   // Yol -> 2 saatlik imzalı adres
            CompanyName = company?.Name,
            Roles = roles.ToList(),
            RequiresPasswordChange = user.Status == AccountStatus.PendingFirstLogin,
            RequiresKvkkConsent = !KvkkNotice.IsAcceptedBy(user),
            KvkkNoticeVersion = KvkkNotice.CurrentVersion,
            IsKvkkNoticeUpdated = user.KvkkAcceptedAt != null && !KvkkNotice.IsAcceptedBy(user),
            Subscription = company is null ? null : SubscriptionNoticeBuilder.Build(company, roles, AppTimeZone.TodayInTurkey())
        };
    }
}