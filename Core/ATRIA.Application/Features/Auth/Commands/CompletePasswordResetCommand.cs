using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Auth.Commands;

// Şifremi unuttum, 3. ekran: 2. ekranın verdiği bilet, yeni şifre ve tekrarı.
public record CompletePasswordResetCommand : IRequest<BaseResult<bool>>
{
    public string ResetToken { get; init; } = string.Empty;
    public string NewPassword { get; init; } = string.Empty;
    public string ConfirmPassword { get; init; } = string.Empty;
}