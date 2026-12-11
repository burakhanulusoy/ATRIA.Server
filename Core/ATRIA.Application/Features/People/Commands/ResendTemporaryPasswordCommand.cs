using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.People.Commands;

// Dönüş: e-postanın gittiği adres ("Yeni geçici şifre ... adresine gönderildi")
public record ResendTemporaryPasswordCommand(Guid UserId) : IRequest<BaseResult<string>>;