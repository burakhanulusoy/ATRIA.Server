using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Auth.Commands;
using ATRIA.Application.Features.Auth.Helpers;
using ATRIA.Application.Features.Auth.Results;
using ATRIA.Application.Features.Auth.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;
using System.Globalization;

namespace ATRIA.Application.Features.Auth.Handlers;

// "Hesabımı güvenliğe al": bütün oturumlar kapanır (damga yenilenir, refresh token'lar iptal, açık sekmeler hemen düşer),
// SecuredAt dolar (giriş, Şifremi unuttum ve token yenileme hesap açılana kadar kapalı: müdürünkini uygulama sahibi, diğerlerini
// İK açar), kişinin diğer bağlantıları iptal, auth.suspicious_activity_reported (Kritik) yazılır, AccountSecuredNotifier haber verir.
// Kayıt numarası bildirim numarasıdır.ConfirmSecureAccountCommand
// Kişinin geçmişi (toplantı, görev, izin, mesaj, rapor) hiçbir şekilde değişmez.
// Kararlar: proje notları, "Profilim P8 kararları (18 Aralık 2026)".
public class ConfirmSecureAccountHandler(
    SuspiciousActivityLinks links,
    UserManager<AppUser> userManager,
    SessionTerminator sessionTerminator,
    TrustedDeviceService trustedDevices,
    AccountSecuredNotifier notifier,
    IAuditLog auditLog,
    IRequestContext requestContext) : IRequestHandler<ConfirmSecureAccountCommand, BaseResult<SecureAccountResult>>
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public async Task<BaseResult<SecureAccountResult>> Handle(ConfirmSecureAccountCommand request, CancellationToken cancellationToken)
    {
        DateTime now = DateTime.UtcNow;

        OpenLink? link = await links.FindAsync(request.Token, now, cancellationToken);
        if (link is null)
        {
            return BaseResult<SecureAccountResult>.Fail(SecureAccountMessages.LinkInvalid);
        }

        (SecurityToken token, AppUser user) = link;
        string sourceTitle = token.ContextTitle ?? "Güvenlik bildirimi";

        bool isManager = await userManager.IsInRoleAsync(user, RoleNames.Manager);

        IReadOnlyList<UserContactRow> recipients = await notifier.GetRecipientsAsync(user, cancellationToken);

        // 1) Bilet, hesap, oturumlar ve kayıt: hepsi aşağıdaki TEK kayıtla yazılır (UpdateSecurityStampAsync
        //    aynı DbContext'in SaveChanges'ini çağırır)
        token.UsedAt = now;
        user.SecuredAt = now;

        user.ClearPendingPhone();   // İK'nın bekleyen telefon değişikliği de iptal (müdür koruması)

        IReadOnlyList<RefreshToken> revokedTokens = await sessionTerminator.RevokeRefreshTokensAsync(user.Id, now);

        await trustedDevices.RevokeAllAsync(user.Id, now, cancellationToken);   // Hiçbir cihaza güvenilmez

        var details = new List<AuditLogDetail>
        {
            new() { Label = SecureAccountMessages.SourceDetailLabel, Value = sourceTitle },
            new() { Label = "Kapatılan oturum", Value = revokedTokens.Count.ToString(Turkish) },
            new() { Label = "Haber verilen", Value = AccountSecuredNotifier.DescribeRecipients(recipients, isManager) }
        };

        if (token.ContextOccurredAt is DateTime occurredAt)
        {
            details.Insert(1, new AuditLogDetail
            {
                Label = "İşlemin zamanı",
                Value = AppTimeZone.ToTurkeyTime(occurredAt).ToString("d MMMM yyyy, HH:mm", Turkish)
            });
        }

        // Giriş yapılmamış istek: işlemi yapan kişinin kendisi (ActorUserId), şirket elle
        AuditLog log = await auditLog.AddAsync(new AuditEntry
        {
            Event = AuditEvents.SuspiciousActivityReported,
            TargetType = AuditTargetType.Person,
            TargetId = user.Id,
            TargetName = user.FullName,
            Summary = $"\"{sourceTitle}\" e-postasından",
            Details = details,
            CompanyId = user.CompanyId,
            ActorUserId = user.Id
        }, cancellationToken);

        IdentityResult saved = await userManager.UpdateSecurityStampAsync(user);
        if (!saved.Succeeded)
        {
            return BaseResult<SecureAccountResult>.Fail(saved.Errors);
        }

        // 2) Kayıttan SONRA: eski erişim token'ları düşer, diğer bağlantılar iptal, İK'ya ve müdüre haber
        await sessionTerminator.AfterStampChangedAsync(user.Id);
        await links.RevokeAllAsync(user.Id, now, cancellationToken);

        string reportNumber = AuditLogItemMapper.FormatNumber(log.Number, log.OccurredAt);
        await notifier.NotifyAsync(user, isManager, recipients,
                        new SecuredReport(reportNumber, now, sourceTitle, requestContext.IpAddress, requestContext.Device));

        return BaseResult<SecureAccountResult>.Success(new SecureAccountResult(reportNumber, now, isManager));
    }
}