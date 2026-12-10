using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Auth.Commands;

// Çıkış: elimdeki refresh token'ı iptal et. Access token zaten kısa ömürlü; Angular onu siler.
public record LogoutCommand : IRequest<BaseResult<object>>
{
    public string RefreshToken { get; init; } = string.Empty;
}