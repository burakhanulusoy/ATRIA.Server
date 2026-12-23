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
    TrustedDeviceService trustedDevices,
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
        DateTime now = DateTime.UtcNow;
        ticket.Token.UsedAt = now;

        string verificationText = verification.Channel == VerificationChannel.Sms ? "SMS kodu" : "E-posta kodu";

        // "Bu cihaza 30 gün güven": cihaz da LoginCompleter'ın kaydıyla yazılır. İlk girişte kutu yok, gelse de sayılmaz.
        IssuedDeviceTrust? trust = null;
        if (request.TrustDevice && TrustedDeviceService.CanTrust(ticket.User))
        {
            trust = trustedDevices.Trust(ticket.User, now);
            verificationText += ", cihaza 30 gün güvenildi";
        }

        LoginResult result = await loginCompleter.CompleteAsync(
            ticket.User, ticket.Token.IsRememberMe, verificationText, cancellationToken);
        result.TrustedDeviceToken = trust?.Value;
        result.TrustedDeviceExpiresAt = trust?.ExpiresAt;

        return BaseResult<LoginResult>.Success(result);
    }
}