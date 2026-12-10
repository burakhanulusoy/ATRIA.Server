using ATRIA.Application.Base;
using ATRIA.Application.Features.Auth.Results;
using MediatR;

namespace ATRIA.Application.Features.Auth.Commands;

// "Yeni şifre belirleme" ekranındaki iki alan.
// Geçici şifreyi tekrar istemiyoruz: kullanıcı az önce onunla giriş yaptı, token bunu kanıtlıyor.
public record SetInitialPasswordCommand : IRequest<BaseResult<LoginResult>>
{
    public string NewPassword { get; init; } = string.Empty;
    public string ConfirmPassword { get; init; } = string.Empty;
}