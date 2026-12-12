using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Messaging.Commands;

// "Mesaj gönder": iki kişi arasındaki sohbeti açar (yoksa oluşturur). Dönüş: sohbet Id'si.
public record StartDirectConversationCommand(Guid UserId) : IRequest<BaseResult<Guid>>;