using ATRIA.Application.Base;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Auth.Commands;
using ATRIA.Application.Features.Auth.Helpers;
using ATRIA.Application.Features.Auth.Results;
using ATRIA.Application.Features.Auth.Services;
using ATRIA.Application.Features.Verification.Models;
using ATRIA.Application.Features.Verification.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using System.Diagnostics;

namespace ATRIA.Application.Features.Auth.Handlers;

// Şifremi unuttum, 1. ekran. Hesabın var olup olmadığı BELLİ EDİLMEZ:
//   - cevap her durumda aynı (hesap yok, uygun değil, 60 saniye dolmadı, saatlik sınır doldu: hepsi "kod gönderdik")
//   - süre de aynı: cevap en az 1,5 saniyede döner (SMS gönderimi zaman alır; süreden hesap anlaşılmasın)
// Kod sadece gerçekten gönderildiyse kayda "Şifre sıfırlama kodu gönderildi" yazılır.
// Kararlar: proje notları, "Profilim P4 kararları (18 Aralık 2026)".
public class RequestPasswordResetHandler(
    PasswordResetAccountFinder accountFinder,
    VerificationCodeService codeService,
    IAuditLog auditLog) : IRequestHandler<RequestPasswordResetCommand, BaseResult<PasswordResetRequestResult>>
{
    private static readonly TimeSpan MinimumDuration = TimeSpan.FromMilliseconds(1500);

    private const int CodeLength = 6;

    public async Task<BaseResult<PasswordResetRequestResult>> Handle(RequestPasswordResetCommand request, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();

        AppUser? user = await accountFinder.FindEligibleAsync(request.CompanyCode, request.LoginName);
        if (user is not null)
        {
            CodeSendResult sent = await codeService.SendSmsAsync(user, VerificationPurpose.PasswordReset, user.PhoneNumber!, cancellationToken);
            if (sent.Succeeded)
            {
                await auditLog.AddAndSaveAsync(new AuditEntry
                {
                    Event = AuditEvents.PasswordResetRequested,
                    TargetType = AuditTargetType.Person,
                    TargetId = user.Id,
                    TargetName = user.FullName,
                    CompanyId = user.CompanyId,
                    ActorKind = AuditActorKind.Anonymous
                }, cancellationToken);
            }
        }

        // Kalan süre kadar bekle: hesap olsa da olmasa da cevap aynı sürede döner
        TimeSpan remaining = MinimumDuration - stopwatch.Elapsed;
        if (remaining > TimeSpan.Zero)
        {
            await Task.Delay(remaining, cancellationToken);
        }

        var result = new PasswordResetRequestResult(
            Message: PasswordResetMessages.CodeSent,
            CodeLength: CodeLength,
            CodeLifetimeSeconds: (int)VerificationRules.CodeLifetime.TotalSeconds,
            ResendAfterSeconds: (int)VerificationRules.ResendInterval.TotalSeconds);

        return BaseResult<PasswordResetRequestResult>.Success(result);
    }
}