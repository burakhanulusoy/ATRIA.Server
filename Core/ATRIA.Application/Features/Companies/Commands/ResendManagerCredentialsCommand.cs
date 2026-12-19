using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Companies.Commands;

// POST /api/admin/companies/{id}/resend-manager-credentials: şirket Kurulumda iken müdüre yeni geçici şifre.
// ManagerEmail isteğe bağlı: kurulumda yanlış yazıldıysa düzeltilmiş adres (boşsa kayıtlı adrese gider).
// Cevap: e-postanın gittiği adres.
public record ResendManagerCredentialsCommand(Guid Id, string? ManagerEmail) : IRequest<BaseResult<string>>;