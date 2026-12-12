using ATRIA.Application.Base;
using ATRIA.Application.Features.Messaging.Results;
using MediatR;

namespace ATRIA.Application.Features.Messaging.Commands;

// "Herkesten sil": mesajın yerinde "Bu mesaj silindi" kalır, metni ve tepkileri silinir
public record DeleteMessageCommand(Guid ConversationId, Guid MessageId) : IRequest<BaseResult<MessageResult>>;