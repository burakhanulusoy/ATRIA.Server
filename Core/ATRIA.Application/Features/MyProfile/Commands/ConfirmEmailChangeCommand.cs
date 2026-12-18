using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.MyProfile.Commands;

// Profilim > E-postayı değiştir, 3. adım: yeni adrese gelen kod. Doğruysa adres değişir.
public record ConfirmEmailChangeCommand : IRequest<BaseResult<bool>>
{
    public string Code { get; init; } = string.Empty;
    public string NewEmail { get; init; } = string.Empty;
}