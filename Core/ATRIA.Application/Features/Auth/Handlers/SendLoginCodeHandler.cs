using ATRIA.Application.Base;
using ATRIA.Application.Features.Auth.Commands;
using ATRIA.Application.Features.Auth.Helpers;
using ATRIA.Application.Features.Auth.Results;
using ATRIA.Application.Features.Auth.Services;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Auth.Handlers;

// Kod ekranı: "Tekrar gönder" ve "Kodu e-postayla gönder". Bilet aynı kalır, süresi uzamaz.
// 60 saniye dolmadıysa ya da sınır dolduysa da 200 döner; ekran Status ve Message'a göre çizilir.
public class SendLoginCodeHandler(
    LoginTicketService loginTickets,
    LoginCodeService loginCodes) : IRequestHandler<SendLoginCodeCommand, BaseResult<LoginChallengeResult>>
{
    public async Task<BaseResult<LoginChallengeResult>> Handle(SendLoginCodeCommand request, CancellationToken cancellationToken)
    {
        OpenLoginTicket? ticket = await loginTickets.FindAsync(request.LoginTicket, cancellationToken);
        if (ticket is null)
        {
            return BaseResult<LoginChallengeResult>.Fail(nameof(request.LoginTicket), LoginCodeMessages.TicketExpired, ErrorType.Unauthorized);
        }

        if (request.Channel == VerificationChannel.Email && !LoginCodeService.CanUseEmail(ticket.User))
        {
            return BaseResult<LoginChallengeResult>.Fail(nameof(request.Channel), LoginCodeMessages.EmailNotAllowed);
        }

        var issued = new IssuedLoginTicket(request.LoginTicket, ticket.Token.ExpiresAt);
        LoginChallengeResult result = await loginCodes.SendAsync(ticket.User, request.Channel, issued, cancellationToken);

        return BaseResult<LoginChallengeResult>.Success(result);
    }
}