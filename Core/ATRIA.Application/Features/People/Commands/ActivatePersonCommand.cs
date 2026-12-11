using ATRIA.Application.Base;
using ATRIA.Application.Features.People.Results;
using MediatR;

namespace ATRIA.Application.Features.People.Commands;

// "Kişiyi ekle ve e-posta gönder": taslağı gerçek hesaba çevirir.
public record ActivatePersonCommand(Guid UserId) : IRequest<BaseResult<ActivatePersonResult>>;