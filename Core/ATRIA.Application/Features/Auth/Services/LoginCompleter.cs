using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Auth.Helpers;
using ATRIA.Application.Features.Auth.Results;
using ATRIA.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Auth.Services;

// Girişin son işi: son giriş zamanı, başarılı giriş kaydı ve token'lar. Oturum açan TEK yer burası;
// kimlik tamamen doğrulandıktan (şifre ve kod) sonra çağrılır.
public class LoginCompleter(
    UserManager<AppUser> userManager,
    IRepository<Company> companyRepository,
    IRepository<RefreshToken> refreshTokenRepository,
    IUnitOfWork unitOfWork,
    IJwtService jwtService,
    IImageStorage imageStorage,
    LoginAuditService loginAudit)
{
    // verificationText: işlem kaydındaki "Doğrulama" satırı ("SMS kodu", "E-posta kodu")
    public async Task<LoginResult> CompleteAsync(
        AppUser user, bool rememberMe, string verificationText, CancellationToken cancellationToken)
    {
        // Son giriş zamanı ("Kişiler" ekranındaki Son giriş sütunu). UpdateAsync kullanıcıyı kaydeder.
        user.LastLoginAt = DateTime.UtcNow;
        await userManager.UpdateAsync(user);

        LoginResult result = await LoginResultBuilder.BuildAsync(user, userManager, jwtService, companyRepository, imageStorage);

        // Kayıt, aşağıdaki SaveChanges'le refresh token'la birlikte yazılır
        await loginAudit.AddSucceededAsync(user, rememberMe, verificationText, cancellationToken);

        // Veritabanına refresh token'ın HASH'i yazılır, kullanıcıya token'ın KENDİSİ bir kez döner
        GeneratedRefreshToken refreshToken = jwtService.CreateRefreshToken(rememberMe);
        refreshTokenRepository.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshToken.Hash,
            ExpiresAt = refreshToken.ExpiresAt,
            IsRememberMe = rememberMe
        });
        await unitOfWork.SaveChangesAsync(cancellationToken);

        result.RefreshToken = refreshToken.Value;
        result.RefreshTokenExpiresAt = refreshToken.ExpiresAt;

        return result;
    }
}