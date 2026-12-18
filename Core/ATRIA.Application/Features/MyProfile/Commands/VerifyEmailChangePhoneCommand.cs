using ATRIA.Application.Base;
using ATRIA.Application.Features.MyProfile.Results;
using MediatR;

namespace ATRIA.Application.Features.MyProfile.Commands;

// Profilim > E-postayı değiştir, 2. adım: telefona gelen kod. Doğruysa yeni adrese e-posta kodu gider.
public record VerifyEmailChangePhoneCommand : IRequest<BaseResult<CodeSentResult>>
{
    public string Code { get; init; } = string.Empty;
    public string NewEmail { get; init; } = string.Empty;
}