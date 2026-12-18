using ATRIA.Application.Base;
using ATRIA.Application.Features.Auth.Results;
using MediatR;

namespace ATRIA.Application.Features.Auth.Commands;

// "Hesabınızı güvenliğe alalım mı?" sayfası açılınca: bağlantının işlemi ve hesabı. Bileti HARCAMAZ
// (e-posta tarayıcıları bağlantıları açar; işlem sadece düğmeyle olur).
public record PreviewSecureAccountCommand : IRequest<BaseResult<SecureAccountPreviewResult>>
{
    public string Token { get; init; } = string.Empty;
}