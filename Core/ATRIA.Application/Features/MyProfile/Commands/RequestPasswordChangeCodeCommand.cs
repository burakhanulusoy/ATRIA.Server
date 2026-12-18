using ATRIA.Application.Base;
using ATRIA.Application.Features.MyProfile.Results;
using MediatR;

namespace ATRIA.Application.Features.MyProfile.Commands;

// Profilim > Şifreyi değiştir, 1. adım: mevcut şifre. Doğruysa kayıtlı telefona kod gider.
public record RequestPasswordChangeCodeCommand : IRequest<BaseResult<PasswordChangeCodeResult>>
{
    public string CurrentPassword { get; init; } = string.Empty;
}