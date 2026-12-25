using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Auth.Helpers;
using ATRIA.Application.Features.Auth.Results;
using ATRIA.Application.Features.Auth.Services;
using ATRIA.Application.Features.MyProfile.Commands;
using ATRIA.Application.Features.MyProfile.Helpers;
using ATRIA.Application.Features.Notifications.Helpers;
using ATRIA.Application.Features.Notifications.Services;
using ATRIA.Application.Features.Verification.Models;
using ATRIA.Application.Features.Verification.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;
using System.Globalization;

namespace ATRIA.Application.Features.MyProfile.Handlers;

// Profilim > Şifreyi değiştir, 2. adım: kod doğruysa yeni şifreyi kaydeder.
// Sıra önemli: yeni şifrenin kuralları ve "şu ankinden farklı" kontrolü KODDAN ÖNCE; kod tek kullanımlık, boşa harcanmasın.
// Başarıda: PasswordChangedAt, güvenlik damgası yenilenir, BÜTÜN refresh token'lar iptal edilir ve bu cihaza yeni token çifti
// verilir (bulunduğun oturum açık kalır, diğer cihazlar bir sonraki istekte düşer), "Şifreniz değiştirildi" e-postası.
// Kararlar: proje notları, "Profilim P5 kararları (18 Aralık 2026)".
public class ChangePasswordHandler(
    UserManager<AppUser> userManager,
    ICurrentUserService currentUser,
    VerificationCodeService codeService,
    SessionTerminator sessionTerminator,
    TrustedDeviceService trustedDevices,
    SuspiciousActivityLinks reportLinks,
    IRepository<RefreshToken> refreshTokenRepository,
    IRepository<Company> companyRepository,
    IUnitOfWork unitOfWork,
    IJwtService jwtService,
    IImageStorage imageStorage,
    IAuditLog auditLog,
    IEmailQueue emailQueue,
    NotificationSender notifications,
    IRequestContext requestContext) : IRequestHandler<ChangePasswordCommand, BaseResult<LoginResult>>
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    private const string UnknownText = "Bilinmiyor";

    public async Task<BaseResult<LoginResult>> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
    {
        AppUser? user = await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString());
        if (user is null)
        {
            return BaseResult<LoginResult>.Unauthorized("Oturumun sona erdi. Lütfen tekrar giriş yap.");
        }

        if (string.IsNullOrWhiteSpace(user.PhoneNumber))
        {
            return BaseResult<LoginResult>.Fail(ProfileMessages.NoPhone);
        }

        // 1) Yeni şifre: şu ankinden farklı ve Identity kurallarına uygun (koddan ÖNCE)
        if (await userManager.CheckPasswordAsync(user, request.NewPassword))
        {
            return BaseResult<LoginResult>.Fail(nameof(request.NewPassword), ProfileMessages.SameAsCurrent);
        }

        foreach (IPasswordValidator<AppUser> passwordValidator in userManager.PasswordValidators)
        {
            IdentityResult validation = await passwordValidator.ValidateAsync(userManager, user, request.NewPassword);
            if (!validation.Succeeded)
            {
                return BaseResult<LoginResult>.Fail(validation.Errors);
            }
        }

        // 2) Kod (5 hak, 3 dakika, tek kullanımlık, kayıtlı numaraya bağlı)
        CodeVerifyResult verified = await codeService.VerifyAsync(
            user, VerificationPurpose.PasswordChange, request.Code, user.PhoneNumber, cancellationToken);
        if (!verified.Succeeded)
        {
            return BaseResult<LoginResult>.Fail(nameof(request.Code), ProfileMessages.ForVerify(verified));
        }

        // 3) Şifre, oturumlar ve kayıt: aşağıdaki UpdateSecurityStampAsync'in TEK kaydıyla yazılır
        DateTime now = DateTime.UtcNow;
        user.PasswordHash = userManager.PasswordHasher.HashPassword(user, request.NewPassword);
        user.PasswordChangedAt = now;

        IReadOnlyList<RefreshToken> revokedTokens = await sessionTerminator.RevokeRefreshTokensAsync(user.Id, now);

        await trustedDevices.RevokeOthersAsync(user.Id, now, cancellationToken);   // Bu cihazın güveni kalır (az önce kodla doğrulandı)

        // Bu cihazın token'ı hangisi? "Oturumum açık kalsın" ayarı yeni token'a taşınır; bulunamazsa kapalı sayılır.
        string? currentHash = string.IsNullOrWhiteSpace(request.RefreshToken) ? null : jwtService.HashRefreshToken(request.RefreshToken);
        RefreshToken? currentToken = revokedTokens.FirstOrDefault(t => t.TokenHash == currentHash);
        bool rememberMe = currentToken?.IsRememberMe ?? false;
        int otherSessions = revokedTokens.Count - (currentToken is null ? 0 : 1);

        await auditLog.AddAsync(new AuditEntry
        {
            Event = AuditEvents.PasswordChanged,
            TargetType = AuditTargetType.Person,
            TargetId = user.Id,
            TargetName = user.FullName,
            Summary = "Profilim'den, telefon koduyla",
            Details = [new AuditLogDetail { Label = "Kapatılan diğer oturum", Value = otherSessions.ToString(Turkish) }]
        }, cancellationToken);

        // "Bu işlemi ben yapmadım" bağlantısı (P8): bilet aşağıdaki kayıtla yazılır, değeri sadece e-postaya girer
        IssuedLink? reportLink = string.IsNullOrWhiteSpace(user.Email) ? null : reportLinks.TryIssue(user, "Şifreniz değiştirildi", now);

        IdentityResult saved = await userManager.UpdateSecurityStampAsync(user);
        if (!saved.Succeeded)
        {
            return BaseResult<LoginResult>.Fail(saved.Errors);
        }

        // 4) Bu cihaz için yeni token çifti (yeni damgayla). Girişteki gibi: refresh token'ın özeti yazılır, kendisi bir kez döner.
        LoginResult result = await LoginResultBuilder.BuildAsync(user, userManager, jwtService, companyRepository, imageStorage);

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

        // 5) Eski erişim token'ları bir sonraki istekte düşer; açık sekmeler token'ını yeniler (eski oturumlar çıkışa düşer)
        await sessionTerminator.AfterStampChangedAsync(user.Id);

        // 6) Bildirim ve bilgi e-postası kayıttan SONRA
        await notifications.SendAsync(user.CompanyId, user.Id, NotificationKind.PasswordChanged, PersonNotificationTexts.PasswordChanged(user));


        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            PasswordChangedEmail email = await BuildEmailAsync(user, user.Email, now, reportLink);
            emailQueue.Enqueue(service => service.SendPasswordChangedAsync(email, CancellationToken.None));
        }

        return BaseResult<LoginResult>.Success(result);
    }

    private async Task<PasswordChangedEmail> BuildEmailAsync(AppUser user, string toEmail, DateTime now, IssuedLink? reportLink)
    {
        Company? company = user.CompanyId is Guid companyId ? await companyRepository.GetByIdAsync(companyId) : null;

        return new PasswordChangedEmail(
            ToEmail: toEmail,
            ToName: user.FullName,
            CompanyName: company?.Name ?? "Atria",
            ChangedAtText: AppTimeZone.ToTurkeyTime(now).ToString("d MMMM yyyy, HH:mm", Turkish),
            IpAddressText: IpAddressDisplay.Format(requestContext.IpAddress),
            DeviceText: requestContext.Device ?? UnknownText,
            ReportLinkToken: reportLink?.Value);
    }
}