using ATRIA.Application.Base;
using ATRIA.Application.Features.MyProfile.Results;
using MediatR;

namespace ATRIA.Application.Features.MyProfile.Commands;

// Profilim > Telefonu değiştir, 3. adımda "Kodu tekrar gönder": yeni numaraya yeni SMS kodu.
// Sadece o numaraya açık bir kod varsa çalışır (yani e-posta kodu doğrulanmışsa).
public record ResendPhoneChangeCodeCommand : IRequest<BaseResult<CodeSentResult>>
{
    public string NewPhoneNumber { get; init; } = string.Empty;
}