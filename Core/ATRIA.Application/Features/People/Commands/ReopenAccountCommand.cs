using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.People.Commands;

// DepartmentId boşsa kişi eski departmanına döner, PhoneNumber boşsa eski numarası kalır.
// Dönüş: geçici şifrenin gittiği adres.
public record ReopenAccountCommand(Guid UserId, Guid? DepartmentId, string? PhoneNumber) : IRequest<BaseResult<string>>;