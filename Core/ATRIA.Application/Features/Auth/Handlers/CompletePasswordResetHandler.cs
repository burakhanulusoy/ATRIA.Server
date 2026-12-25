using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Auth.Commands;
using ATRIA.Application.Features.Auth.Helpers;
using ATRIA.Application.Features.Auth.Services;
using ATRIA.Application.Features.Notifications.Helpers;
using ATRIA.Application.Features.Notifications.Services;
using ATRIA.Application.Helpers;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;
using System.Globalization;

namespace ATRIA.Application.Features.Auth.Handlers;

// Şifremi unuttum, 3. ekran: bilet geçerliyse yeni şifreyi kaydeder.
// Başarıda: kilit ve hatalı deneme sayacı sıfırlanır, güvenlik damgası yenilenir, BÜTÜN refresh token'lar iptal edilir
// (bütün cihazlardaki oturumlar kapanır), PasswordChangedAt dolar, "Şifreniz sıfırlandı" e-postası gider.
// Açık erişim token'ları damga kontrolüyle (P5) bir sonraki istekte düşer; açık sekmelere SessionsChanged gider.
// Kararlar: proje notları, "Profilim P4 kararları (18 Aralık 2026)".
public class CompletePasswordResetHandler(
    ISecurityTokenStore tokenStore,
    UserManager<AppUser> userManager,
    SessionTerminator sessionTerminator,
    TrustedDeviceService trustedDevices,
    SuspiciousActivityLinks reportLinks,
    IRepository<Company> companyRepository,
    IAuditLog auditLog,
    IEmailQueue emailQueue,
    NotificationSender notifications,
    IRequestContext requestContext) : IRequestHandler<CompletePasswordResetCommand, BaseResult<bool>>
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    private const string UnknownText = "Bilinmiyor";

    public async Task<BaseResult<bool>> Handle(CompletePasswordResetCommand request, CancellationToken cancellationToken)
    {
        DateTime now = DateTime.UtcNow;

        // 1) Bilet: kullanılmamış, iptal edilmemiş ve 10 dakikası dolmamış olmalı
        SecurityToken? ticket = await tokenStore.GetValidAsync(
            SecureToken.Hash(request.ResetToken), SecurityTokenPurpose.PasswordReset, now, cancellationToken);
        if (ticket is null)
        {
            return BaseResult<bool>.Fail(PasswordResetMessages.TicketExpired);
        }

        // 2) Hesap hâlâ aktif mi (bilet alındıktan sonra kapatılmış olabilir)
        AppUser? user = await userManager.FindByIdAsync(ticket.UserId.ToString());
        if (user is null || user.Status != AccountStatus.Active)
        {
            return BaseResult<bool>.Fail(PasswordResetMessages.TicketExpired);
        }

        // 3) Yeni şifre şu ankinden farklı olmalı; Identity'nin kuralları da son kez kontrol edilir
        if (await userManager.CheckPasswordAsync(user, request.NewPassword))
        {
            return BaseResult<bool>.Fail(nameof(request.NewPassword), PasswordResetMessages.SameAsCurrent);
        }

        foreach (IPasswordValidator<AppUser> passwordValidator in userManager.PasswordValidators)
        {
            IdentityResult validation = await passwordValidator.ValidateAsync(userManager, user, request.NewPassword);
            if (!validation.Succeeded)
            {
                return BaseResult<bool>.Fail(validation.Errors);
            }
        }

        // 4) Şifre, kilit, bilet, oturumlar ve kayıt: hepsi aşağıdaki TEK kayıtla yazılır (UpdateSecurityStampAsync
        //    aynı DbContext'in SaveChanges'ini çağırır): ikisi birlikte kaydedilir ya da hiçbiri.
        user.PasswordHash = userManager.PasswordHasher.HashPassword(user, request.NewPassword);
        user.PasswordChangedAt = now;
        user.AccessFailedCount = 0;
        user.LockoutEnd = null;

        ticket.UsedAt = now;   // Tek kullanımlık

        IReadOnlyList<RefreshToken> revokedTokens = await sessionTerminator.RevokeRefreshTokensAsync(user.Id, now);

        await trustedDevices.RevokeAllAsync(user.Id, now, cancellationToken);   // Yeni şifreyle ilk girişte kod yeniden sorulur

        await auditLog.AddAsync(new AuditEntry
        {
            Event = AuditEvents.PasswordReset,
            TargetType = AuditTargetType.Person,
            TargetId = user.Id,
            TargetName = user.FullName,
            Summary = "Şifremi unuttum ile, telefon koduyla",
            Details = [new AuditLogDetail { Label = "Kapatılan oturum", Value = revokedTokens.Count.ToString(Turkish) }],
            CompanyId = user.CompanyId,
            ActorKind = AuditActorKind.Anonymous
        }, cancellationToken);

        // "Bu işlemi ben yapmadım" bağlantısı (P8): bilet aşağıdaki kayıtla yazılır, değeri sadece e-postaya girer
        IssuedLink? reportLink = string.IsNullOrWhiteSpace(user.Email) ? null : reportLinks.TryIssue(user, "Şifreniz sıfırlandı", now);

        IdentityResult saved = await userManager.UpdateSecurityStampAsync(user);
        if (!saved.Succeeded)
        {
            return BaseResult<bool>.Fail(saved.Errors);
        }

        // Eski erişim token'ları bir sonraki istekte düşer, açık sekmeler haberdar olur
        await sessionTerminator.AfterStampChangedAsync(user.Id);

        // 5) Bildirim ve bilgi e-postası kayıttan SONRA: kayıt başarısızsa ikisi de gitmez
        await notifications.SendAsync(user.CompanyId, user.Id, NotificationKind.PasswordChanged, PersonNotificationTexts.PasswordChanged(user));



        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            PasswordChangedEmail email = await BuildEmailAsync(user, user.Email, now, reportLink);
            emailQueue.Enqueue(service => service.SendPasswordResetAsync(email, CancellationToken.None));
        }

        return BaseResult<bool>.Success(true);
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