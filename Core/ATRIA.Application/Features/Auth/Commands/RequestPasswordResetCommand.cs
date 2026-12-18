using ATRIA.Application.Base;
using ATRIA.Application.Features.Auth.Results;
using MediatR;

namespace ATRIA.Application.Features.Auth.Commands;

// Şifremi unuttum, 1. ekran: şirket kodu ve kullanıcı adı. Şirket kodu BOŞ ise uygulama sahibi.
public record RequestPasswordResetCommand : IRequest<BaseResult<PasswordResetRequestResult>>
{
    public string CompanyCode { get; init; } = string.Empty;
    public string LoginName { get; init; } = string.Empty;
}