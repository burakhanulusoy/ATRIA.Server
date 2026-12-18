using ATRIA.Application.Base;
using ATRIA.Application.Features.MyProfile.Results;
using MediatR;

namespace ATRIA.Application.Features.MyProfile.Commands;

// Profilim > E-postayı değiştir, 3. adımda "Kodu tekrar gönder": yeni adrese yeni kod.
// Sadece o adrese açık bir kod varsa çalışır (yani telefon kodu doğrulanmışsa).
public record ResendEmailChangeCodeCommand : IRequest<BaseResult<CodeSentResult>>
{
    public string NewEmail { get; init; } = string.Empty;
}