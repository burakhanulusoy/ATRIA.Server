using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Auth.Services;
using ATRIA.Application.Features.MyProfile.Commands;
using ATRIA.Application.Features.MyProfile.Helpers;
using ATRIA.Application.Features.MyProfile.Services;
using ATRIA.Application.Features.Notifications.Helpers;
using ATRIA.Application.Features.Notifications.Services;
using ATRIA.Application.Features.Verification.Models;
using ATRIA.Application.Features.Verification.Services;
using ATRIA.Application.Helpers;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;
using System.Globalization;

namespace ATRIA.Application.Features.MyProfile.Handlers;

// Profilim > E-postayı değiştir, 3. adım: yeni adrese gelen kod doğruysa adres değişir.
// Oturumlar kapanmaz (e-posta giriş bilgisi değil; kullanıcı adı aynı). EmailChangedAt dolar: telefon 24 saat değişmez (P7).
// Kayıt account.email_changed (değer yazılmaz); eski adrese "E-posta adresiniz değiştirildi" kayıttan SONRA kuyruğa girer.
// Kararlar: proje notları, "Profilim P6 kararları (18 Aralık 2026)".
public class ConfirmEmailChangeHandler(
    UserManager<AppUser> userManager,
    ICurrentUserService currentUser,
    EmailChangeGuard emailGuard,
    VerificationCodeService codeService,
    SuspiciousActivityLinks reportLinks,
    IRepository<Company> companyRepository,
    IAuditLog auditLog,
    AuditPersonDescriber personDescriber,
    IEmailQueue emailQueue,
    NotificationSender notifications,
    IRequestContext requestContext) : IRequestHandler<ConfirmEmailChangeCommand, BaseResult<bool>>
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    private const string UnknownText = "Bilinmiyor";

    public async Task<BaseResult<bool>> Handle(ConfirmEmailChangeCommand request, CancellationToken cancellationToken)
    {
        AppUser? user = await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString());
        if (user is null)
        {
            return BaseResult<bool>.Unauthorized("Oturumun sona erdi. Lütfen tekrar giriş yap.");
        }

        DateTime now = DateTime.UtcNow;

        // 1) Kurallar son kez (adımlar arasında telefon değişmiş ya da adres başka hesaba verilmiş olabilir)
        string? cooldownError = EmailChangeGuard.CheckCooldown(user, now);
        if (cooldownError is not null)
        {
            return BaseResult<bool>.Fail(cooldownError);
        }

        string newEmail = EmailChangeGuard.Normalize(request.NewEmail);
        string? emailError = await emailGuard.CheckNewEmailAsync(user, newEmail);
        if (emailError is not null)
        {
            return BaseResult<bool>.Fail(nameof(request.NewEmail), emailError);
        }

        // 2) Yeni adrese gelen kod (bu adrese bağlı; 5 hak, 3 dakika)
        CodeVerifyResult verified = await codeService.VerifyAsync(
            user, VerificationPurpose.EmailChangeNewEmail, request.Code, newEmail, cancellationToken);
        if (!verified.Succeeded)
        {
            return BaseResult<bool>.Fail(nameof(request.Code), ProfileMessages.ForVerify(verified));
        }

        // 3) Adres ve kayıt: aşağıdaki UpdateAsync'in TEK kaydıyla yazılır (NormalizedEmail'i de günceller)
        string? previousEmail = user.Email;
        user.Email = newEmail;
        user.EmailChangedAt = now;

        var changes = new AuditChangeList();
        changes.TrackHidden("E-posta", previousEmail, newEmail);

        await auditLog.AddAsync(new AuditEntry
        {
            Event = AuditEvents.EmailChanged,
            TargetType = AuditTargetType.Person,
            TargetId = user.Id,
            TargetName = user.FullName,
            TargetDetail = await personDescriber.DescribeAsync(user),
            Summary = "Kendisi değiştirdi (telefon ve e-posta koduyla)",
            Changes = changes.Items,
            Details = [new AuditLogDetail { Label = "E-posta bildirimi", Value = "Eski adrese gönderildi" }]
        }, cancellationToken);

        // "Bu işlemi ben yapmadım" bağlantısı (P8) ESKİ adrese giden e-postaya: bilet aşağıdaki kayıtla yazılır
        IssuedLink? reportLink = string.IsNullOrWhiteSpace(previousEmail) ? null : reportLinks.TryIssue(user, "E-posta adresiniz değiştirildi", now);

        IdentityResult saved = await userManager.UpdateAsync(user);
        if (!saved.Succeeded)
        {
            return BaseResult<bool>.Fail(saved.Errors);
        }

        // 4) Bildirim ve eski adrese bilgi e-postası (yeni adres maskeli)
        await notifications.SendAsync(user.CompanyId, user.Id, NotificationKind.EmailChanged, PersonNotificationTexts.EmailChanged(user));


        if (!string.IsNullOrWhiteSpace(previousEmail))
        {
            SelfContactChangedEmail email = await BuildEmailAsync(user, previousEmail, ContactMask.Email(newEmail), now, reportLink);
            emailQueue.Enqueue(service => service.SendSelfEmailChangedAsync(email, CancellationToken.None));
        }

        return BaseResult<bool>.Success(true);
    }

    private async Task<SelfContactChangedEmail> BuildEmailAsync(AppUser user, string toEmail, string newValueText, DateTime now, IssuedLink? reportLink)
    {
        Company? company = user.CompanyId is Guid companyId ? await companyRepository.GetByIdAsync(companyId) : null;

        return new SelfContactChangedEmail(
            ToEmail: toEmail,
            ToName: user.FullName,
            CompanyName: company?.Name ?? "Atria",
            NewValueText: newValueText,
            ChangedAtText: AppTimeZone.ToTurkeyTime(now).ToString("d MMMM yyyy, HH:mm", Turkish),
            IpAddressText: IpAddressDisplay.Format(requestContext.IpAddress),
            DeviceText: requestContext.Device ?? UnknownText,
            ReportLinkToken: reportLink?.Value);
    }
}