using ATRIA.Application.Base;
using ATRIA.Application.Features.MyProfile.Results;
using MediatR;

namespace ATRIA.Application.Features.MyProfile.Commands;

// Profilim > Telefonu değiştir, 1. adım: mevcut şifre ve yeni numara. Uygunsa kayıtlı e-postaya kod gider.
// "Kodu tekrar gönder" (e-posta) de bu adımı aynı gövdeyle yeniden çağırır.
public record RequestPhoneChangeCodeCommand : IRequest<BaseResult<CodeSentResult>>
{
    public string CurrentPassword { get; init; } = string.Empty;
    public string NewPhoneNumber { get; init; } = string.Empty;   // +905331234560
}