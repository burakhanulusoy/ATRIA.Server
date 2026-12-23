using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Companies.Commands;

// POST /api/admin/companies/{id}/resend-manager-credentials: müdüre yeni geçici şifre. İki durumda:
//   1) Müdür ilk girişini bekliyor (yeni kurulan şirket ya da hesabı yeniden açılmış müdür)
//   2) Müdür hesabını güvenliğe aldı: hesap açılır. Müdür hesabını sadece uygulama sahibi açar, İK açamaz.
// ManagerEmail ve ManagerPhone isteğe bağlı: yanlışsa ya da başkası değiştirdiyse doğrusu (boşsa kayıtlı olan kalır).
// Telefon önemli: ilk girişte kod SMS'le gelir.
// IdentityVerified: "Müdürle görüştüm, kimliğini doğruladım". Yeni kurulan şirket dışında zorunlu.
// Cevap: e-postanın gittiği adres.
public record ResendManagerCredentialsCommand(
    Guid Id, string? ManagerEmail, string? ManagerPhone = null, bool IdentityVerified = false) : IRequest<BaseResult<string>>;