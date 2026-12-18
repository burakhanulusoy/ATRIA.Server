using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Auth.Commands;

// "Bu işlemi ben yaptım" düğmesi: bağlantı geçersiz olur, başka bir şey yapılmaz.
public record DismissSecureAccountCommand : IRequest<BaseResult<bool>>
{
    public string Token { get; init; } = string.Empty;
}