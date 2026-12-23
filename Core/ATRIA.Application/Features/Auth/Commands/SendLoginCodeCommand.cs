using ATRIA.Application.Base;
using ATRIA.Application.Features.Auth.Results;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Auth.Commands;

// Kod ekranındaki "Tekrar gönder" (Sms) ve "Kodu e-postayla gönder" (Email).
public record SendLoginCodeCommand(string LoginTicket, VerificationChannel Channel) : IRequest<BaseResult<LoginChallengeResult>>;