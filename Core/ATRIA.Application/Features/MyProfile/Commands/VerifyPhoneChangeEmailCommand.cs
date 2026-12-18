using ATRIA.Application.Base;
using ATRIA.Application.Features.MyProfile.Results;
using MediatR;

namespace ATRIA.Application.Features.MyProfile.Commands;

// Profilim > Telefonu değiştir, 2. adım: e-postaya gelen kod. Doğruysa yeni numaraya SMS kodu gider.
public record VerifyPhoneChangeEmailCommand : IRequest<BaseResult<CodeSentResult>>
{
    public string Code { get; init; } = string.Empty;
    public string NewPhoneNumber { get; init; } = string.Empty;
}