using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Companies.Commands;

// POST /api/admin/companies/{id}/resend-manager-credentials: şirket Kurulumda iken müdüre yeni geçici şifre.
// ManagerEmail ve ManagerPhone isteğe bağlı: kurulumda yanlış yazıldıysa doğrusu (boşsa kayıtlı olan kalır).
// Telefon önemli: ilk girişte kod SMS'le gelir ve şirkette numarayı düzeltecek İK henüz yoktur.
// Cevap: e-postanın gittiği adres.
public record ResendManagerCredentialsCommand(Guid Id, string? ManagerEmail, string? ManagerPhone = null) : IRequest<BaseResult<string>>;