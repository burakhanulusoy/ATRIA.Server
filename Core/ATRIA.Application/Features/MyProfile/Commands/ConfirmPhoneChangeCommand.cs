using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.MyProfile.Commands;

// Profilim > Telefonu değiştir, 3. adım: yeni numaraya gelen kod. Doğruysa numara değişir.
public record ConfirmPhoneChangeCommand : IRequest<BaseResult<bool>>
{
    public string Code { get; init; } = string.Empty;
    public string NewPhoneNumber { get; init; } = string.Empty;
}