using ATRIA.Application.Base;
using ATRIA.Application.Features.Auth.Results;
using MediatR;

namespace ATRIA.Application.Features.Auth.Commands;

// Şifremi unuttum, 2. ekran: telefona gelen 6 haneli kod. Hesap yine şirket kodu ve kullanıcı adıyla bulunur.
public record VerifyPasswordResetCommand : IRequest<BaseResult<PasswordResetTicketResult>>
{
    public string CompanyCode { get; init; } = string.Empty;
    public string LoginName { get; init; } = string.Empty;
    public string Code { get; init; } = string.Empty;
}