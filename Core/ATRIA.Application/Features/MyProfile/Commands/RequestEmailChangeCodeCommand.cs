using ATRIA.Application.Base;
using ATRIA.Application.Features.MyProfile.Results;
using MediatR;

namespace ATRIA.Application.Features.MyProfile.Commands;

// Profilim > E-postayı değiştir, 1. adım: mevcut şifre ve yeni adres. Uygunsa kayıtlı telefona SMS kodu gider.
// "Kodu tekrar gönder" (SMS) de bu adımı aynı gövdeyle yeniden çağırır.
public record RequestEmailChangeCodeCommand : IRequest<BaseResult<CodeSentResult>>
{
    public string CurrentPassword { get; init; } = string.Empty;
    public string NewEmail { get; init; } = string.Empty;
}