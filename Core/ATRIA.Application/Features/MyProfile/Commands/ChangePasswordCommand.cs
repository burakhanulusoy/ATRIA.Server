using ATRIA.Application.Base;
using ATRIA.Application.Features.Auth.Results;
using MediatR;

namespace ATRIA.Application.Features.MyProfile.Commands;

// Profilim > Şifreyi değiştir, 2. adım: telefona gelen kod, yeni şifre ve tekrarı.
// RefreshToken: bu cihazın şu anki refresh token'ı ("Oturumum açık kalsın" ayarı korunsun diye). Boş gelebilir.
// Cevap: bu cihaz için YENİ token çifti (diğer cihazlardaki oturumlar kapanır, bu cihaz açık kalır).
public record ChangePasswordCommand : IRequest<BaseResult<LoginResult>>
{
    public string Code { get; init; } = string.Empty;
    public string NewPassword { get; init; } = string.Empty;
    public string ConfirmPassword { get; init; } = string.Empty;
    public string? RefreshToken { get; init; }
}