using ATRIA.Application.Base;
using ATRIA.Application.Features.Auth.Results;
using MediatR;

namespace ATRIA.Application.Features.Auth.Commands;

// Girişin 2. adımı, SMS kodu yerine yedek kodla (sadece uygulama sahibi). Code: "ABCD-2345"; tire ve harf boyutu önemsiz.
public record LoginWithBackupCodeCommand(string LoginTicket, string Code, bool TrustDevice = false) : IRequest<BaseResult<LoginResult>>;