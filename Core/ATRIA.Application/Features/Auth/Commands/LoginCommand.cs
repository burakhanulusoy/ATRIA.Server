using ATRIA.Application.Base;
using ATRIA.Application.Features.Auth.Results;
using MediatR;

namespace ATRIA.Application.Features.Auth.Commands;

// Giriş ekranındaki üç alan.
// CompanyCode BOŞ gelirse uygulama sahibi girişi sayılır (uygulama sahibinin şirketi yok).
public record LoginCommand : IRequest<BaseResult<LoginResult>>
{
    public string CompanyCode { get; init; } = string.Empty;
    public string LoginName { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    // YENİ: Giriş ekranındaki "Oturumum açık kalsın" kutusu. Seçiliyse refresh token 30 gün, değilse 12 saat.
    public bool RememberMe { get; init; }
}