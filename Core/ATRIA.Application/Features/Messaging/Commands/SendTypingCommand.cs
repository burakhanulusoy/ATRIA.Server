using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Messaging.Commands;

// "Yazıyorum". Angular yazarken EN FAZLA 3 saniyede bir gönderir. Kaydedilmez, sadece yayınlanır.
public record SendTypingCommand(Guid ConversationId) : IRequest<BaseResult<bool>>;