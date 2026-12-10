using ATRIA.Application.Base;
using ATRIA.Application.Features.Auth.Results;
using MediatR;

namespace ATRIA.Application.Features.Auth.Commands;

// "Access token'ımın süresi doldu, yenisini ver." Access token GÖNDERİLMEZ (süresi dolmuş olabilir);
// kim olduğunu refresh token'dan buluyoruz.
public record RefreshTokenCommand : IRequest<BaseResult<LoginResult>>
{
    public string RefreshToken { get; init; } = string.Empty;
}