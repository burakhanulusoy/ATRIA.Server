using ATRIA.Application.Base;
using ATRIA.Application.Features.Messaging.Results;
using MediatR;

namespace ATRIA.Application.Features.Messaging.Commands;

// Pin = true: sabitle, false: sabitlemeyi kaldır
public record PinMessageCommand(Guid ConversationId, Guid MessageId, bool Pin) : IRequest<BaseResult<PinStateResult>>;