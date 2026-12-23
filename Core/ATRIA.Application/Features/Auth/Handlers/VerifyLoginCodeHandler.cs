using ATRIA.Application.Base;
using ATRIA.Application.Features.Auth.Commands;
using ATRIA.Application.Features.Auth.Helpers;
using ATRIA.Application.Features.Auth.Results;
using ATRIA.Application.Features.Auth.Services;
using ATRIA.Application.Features.Verification.Models;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Auth.Handlers;

// Girişin 2. adımı: bilet ve kod doğruysa oturum açılır.
// Bilet geçersizse 401 (Angular giriş ekranına döner), kod yanlışsa 400 (kişi aynı ekranda kalır).
public class VerifyLoginCodeHandler(
    LoginTicketService loginTickets,
    LoginCodeService loginCodes,
    LoginCompleter loginCompleter,
    LoginCodeAlertNotifier alertNotifier) : IRequestHandler<VerifyLoginCodeCommand, BaseResult<LoginResult>>
{
    public async Task<BaseResult<LoginResult>> Handle(VerifyLoginCodeCommand request, CancellationToken cancellationToken)
    {
        OpenLoginTicket? ticket = await loginTickets.FindAsync(request.LoginTicket, cancellationToken);
        if (ticket is null)
        {
            return BaseResult<LoginResult>.Fail(nameof(request.LoginTicket), LoginCodeMessages.TicketExpired, ErrorType.Unauthorized);
        }

        LoginCodeVerification verification = await loginCodes.VerifyAsync(ticket.User, request.Code, cancellationToken);
        if (!verification.Result.Succeeded)
        {
            if (verification.Result.Status == CodeVerifyStatus.AttemptsExhausted)
            {
                await alertNotifier.NotifyAttemptsExhaustedAsync(ticket.User, cancellationToken);
            }

            return BaseResult<LoginResult>.Fail(nameof(request.Code), LoginCodeMessages.ForVerify(verification.Result));
        }

        // Bilet tek kullanımlık; değişiklik LoginCompleter'ın kaydıyla yazılır
        ticket.Token.UsedAt = DateTime.UtcNow;

        string verificationText = verification.Channel == VerificationChannel.Sms ? "SMS kodu" : "E-posta kodu";
        LoginResult result = await loginCompleter.CompleteAsync(
            ticket.User, ticket.Token.IsRememberMe, verificationText, cancellationToken);

        return BaseResult<LoginResult>.Success(result);
    }
}