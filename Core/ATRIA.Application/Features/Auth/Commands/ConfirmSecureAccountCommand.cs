using ATRIA.Application.Base;
using ATRIA.Application.Features.Auth.Results;
using MediatR;

namespace ATRIA.Application.Features.Auth.Commands;

// "Hesabımı güvenliğe al" düğmesi: bütün oturumlar kapanır, hesap yeniden açılana kadar giriş ve şifre sıfırlama kapalı.
public record ConfirmSecureAccountCommand : IRequest<BaseResult<SecureAccountResult>>
{
    public string Token { get; init; } = string.Empty;
}