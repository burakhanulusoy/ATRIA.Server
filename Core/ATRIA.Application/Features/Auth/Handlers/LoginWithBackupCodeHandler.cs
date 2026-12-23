using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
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

namespace ATRIA.Application.Features.Auth.Handlers;

// Yedek kodla giriş. Bilet yine şart: şifresi doğru girilmemiş biri kod deneyemez.
// 5 yanlışta bilet geçersiz olur (şifre yeniden istenir), kayda yazılır ve hesap sahibine en fazla saatte bir e-posta gider.
public class LoginWithBackupCodeHandler(
    LoginTicketService loginTickets,
    BackupCodeService backupCodes,
    LoginCompleter loginCompleter,
    BackupCodeUsedNotifier usedNotifier,
    LoginCodeAlertNotifier alertNotifier,
    IAuditLog auditLog,
    IAuditLogStore auditLogStore,
    IUnitOfWork unitOfWork) : IRequestHandler<LoginWithBackupCodeCommand, BaseResult<LoginResult>>
{
    private static readonly TimeSpan AlertInterval = TimeSpan.FromHours(1);

    public async Task<BaseResult<LoginResult>> Handle(LoginWithBackupCodeCommand request, CancellationToken cancellationToken)
    {
        OpenLoginTicket? ticket = await loginTickets.FindAsync(request.LoginTicket, cancellationToken);
        if (ticket is null)
        {
            return BaseResult<LoginResult>.Fail(nameof(request.LoginTicket), LoginCodeMessages.TicketExpired, ErrorType.Unauthorized);
        }

        AppUser user = ticket.User;
        if (!BackupCodeService.IsAvailableFor(user))
        {
            return BaseResult<LoginResult>.Fail(nameof(request.Code), LoginCodeMessages.BackupCodeNotAvailable);
        }

        int? remaining = await backupCodes.UseAsync(user, request.Code, DateTime.UtcNow, cancellationToken);
        if (remaining is null)
        {
            return await RejectAsync(ticket, cancellationToken);
        }

        await auditLog.AddAsync(new AuditEntry
        {
            Event = AuditEvents.BackupCodeUsed,
            TargetType = AuditTargetType.Person,
            TargetId = user.Id,
            TargetName = user.FullName,
            Summary = $"Kalan kod: {remaining}",
            CompanyId = user.CompanyId,
            ActorUserId = user.Id
        }, cancellationToken);

        LoginResult result = await loginCompleter.CompleteTicketAsync(ticket, request.TrustDevice, "Yedek kod", cancellationToken);
        usedNotifier.Notify(user, remaining.Value);

        return BaseResult<LoginResult>.Success(result);
    }

    private async Task<BaseResult<LoginResult>> RejectAsync(OpenLoginTicket ticket, CancellationToken cancellationToken)
    {
        int left = LoginTicketService.CountFailedAttempt(ticket.Token, DateTime.UtcNow);
        if (left > 0)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return BaseResult<LoginResult>.Fail(nameof(LoginWithBackupCodeCommand.Code), LoginCodeMessages.WrongBackupCode(left));
        }

        // Bu kayıt henüz yazılmadı: sorgu sadece önceki uyarıları görür
        AppUser user = ticket.User;
        bool alertedRecently = await auditLogStore.ExistsSinceAsync(
            AuditEvents.VerificationFailed.Code, DateTime.UtcNow - AlertInterval, user.Id, null, cancellationToken);

        await auditLog.AddAsync(new AuditEntry
        {
            Event = AuditEvents.VerificationFailed,
            TargetType = AuditTargetType.Person,
            TargetId = user.Id,
            TargetName = user.FullName,
            Summary = $"{LoginTicketService.MaxFailedAttempts} yanlış deneme",
            Details = [new AuditLogDetail { Label = "Amaç", Value = "Giriş (yedek kod)" }],
            CompanyId = user.CompanyId,
            ActorKind = AuditActorKind.Anonymous
        }, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (!alertedRecently)
        {
            await alertNotifier.NotifyAttemptsExhaustedAsync(user, cancellationToken);
        }

        return BaseResult<LoginResult>.Fail(
            nameof(LoginWithBackupCodeCommand.LoginTicket), LoginCodeMessages.BackupAttemptsExhausted, ErrorType.Unauthorized);
    }
}