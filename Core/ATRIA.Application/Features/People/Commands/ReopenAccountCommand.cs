using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.People.Commands;

// DepartmentId boşsa kişi eski departmanına döner. Dönüş: geçici şifrenin gittiği adres.
public record ReopenAccountCommand(Guid UserId, Guid? DepartmentId) : IRequest<BaseResult<string>>;