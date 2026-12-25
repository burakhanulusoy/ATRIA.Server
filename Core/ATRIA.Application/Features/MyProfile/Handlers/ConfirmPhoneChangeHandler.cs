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

// Profilim > Telefonu değiştir, 3. adım: yeni numaraya gelen kod doğruysa numara değişir.
// Numara alana doğrudan yazılır (SetPhoneNumberAsync güvenlik damgasını yenilerdi, bütün oturumlar düşerdi).
// Oturumlar kapanmaz; PhoneChangedAt dolar: e-posta 24 saat değişmez (P6).
// Kayıt account.phone_changed (değer yazılmaz); kayıtlı adrese "Telefon numaranız değiştirildi" kayıttan SONRA kuyruğa girer.
// Eski numaraya bilgi SMS'i yok: TurkeySMS OTP'de metin sabit.
// Kararlar: proje notları, "Profilim P7 kararları (18 Aralık 2026)".
public class ConfirmPhoneChangeHandler(
    UserManager<AppUser> userManager,
    ICurrentUserService currentUser,
    PhoneChangeGuard phoneGuard,
    VerificationCodeService codeService,
    TrustedDeviceService trustedDevices,
    SuspiciousActivityLinks reportLinks,
    IRepository<Company> companyRepository,
    IAuditLog auditLog,
    AuditPersonDescriber personDescriber,
    IEmailQueue emailQueue,
    NotificationSender notifications,
    IRequestContext requestContext) : IRequestHandler<ConfirmPhoneChangeCommand, BaseResult<bool>>
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    private const string UnknownText = "Bilinmiyor";

    public async Task<BaseResult<bool>> Handle(ConfirmPhoneChangeCommand request, CancellationToken cancellationToken)
    {
        AppUser? user = await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString());
        if (user is null)
        {
            return BaseResult<bool>.Unauthorized("Oturumun sona erdi. Lütfen tekrar giriş yap.");
        }

        DateTime now = DateTime.UtcNow;

        // 1) Kurallar son kez (adımlar arasında e-posta değişmiş ya da numara başka hesaba verilmiş olabilir)
        string? cooldownError = PhoneChangeGuard.CheckCooldown(user, now);
        if (cooldownError is not null)
        {
            return BaseResult<bool>.Fail(cooldownError);
        }

        string newPhoneNumber = PhoneChangeGuard.Normalize(request.NewPhoneNumber);
        string? phoneError = await phoneGuard.CheckNewPhoneAsync(user, newPhoneNumber, cancellationToken);
        if (phoneError is not null)
        {
            return BaseResult<bool>.Fail(nameof(request.NewPhoneNumber), phoneError);
        }

        // 2) Yeni numaraya gelen kod (bu numaraya bağlı; 5 hak, 3 dakika)
        CodeVerifyResult verified = await codeService.VerifyAsync(
            user, VerificationPurpose.PhoneChangeNewPhone, request.Code, newPhoneNumber, cancellationToken);
        if (!verified.Succeeded)
        {
            return BaseResult<bool>.Fail(nameof(request.Code), ProfileMessages.ForVerify(verified));
        }

        // 3) Numara ve kayıt: aşağıdaki UpdateAsync'in TEK kaydıyla yazılır
        string? previousPhoneNumber = user.PhoneNumber;
        user.PhoneNumber = newPhoneNumber;
        user.PhoneChangedAt = now;

        user.ClearPendingPhone();   // İK'nın bekleyen değişikliği varsa kişinin kendi seçimi geçerli

        await trustedDevices.RevokeOthersAsync(user.Id, now, cancellationToken);   // Bu cihazın güveni kalır (az önce kodla doğrulandı)

        var changes = new AuditChangeList();
        changes.TrackHidden("Telefon", previousPhoneNumber, newPhoneNumber);

        await auditLog.AddAsync(new AuditEntry
        {
            Event = AuditEvents.PhoneChanged,
            TargetType = AuditTargetType.Person,
            TargetId = user.Id,
            TargetName = user.FullName,
            TargetDetail = await personDescriber.DescribeAsync(user),
            Summary = "Kendisi değiştirdi (e-posta ve telefon koduyla)",
            Changes = changes.Items,
            Details = [new AuditLogDetail { Label = "E-posta bildirimi", Value = "Kayıtlı adrese gönderildi" }]
        }, cancellationToken);

        // "Bu işlemi ben yapmadım" bağlantısı (P8): bilet aşağıdaki kayıtla yazılır, değeri sadece e-postaya girer
        IssuedLink? reportLink = string.IsNullOrWhiteSpace(user.Email) ? null : reportLinks.TryIssue(user, "Telefon numaranız değiştirildi", now);


        IdentityResult saved = await userManager.UpdateAsync(user);
        if (!saved.Succeeded)
        {
            return BaseResult<bool>.Fail(saved.Errors);
        }

        // 4) Bildirim ve kayıtlı adrese bilgi e-postası (yeni numara maskeli)
        await notifications.SendAsync(user.CompanyId, user.Id, NotificationKind.PhoneChanged, PersonNotificationTexts.PhoneChanged(user));



        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            SelfContactChangedEmail email = await BuildEmailAsync(user, user.Email, ContactMask.Phone(newPhoneNumber), now, reportLink);
            emailQueue.Enqueue(service => service.SendSelfPhoneChangedAsync(email, CancellationToken.None));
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