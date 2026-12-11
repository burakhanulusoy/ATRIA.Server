using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.People.Commands;

public record RemoveProfilePhotoCommand(Guid UserId) : IRequest<BaseResult<bool>>;