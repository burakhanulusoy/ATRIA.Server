using ATRIA.Application.Base;
using ATRIA.Application.Features.Messaging.Results;
using MediatR;

namespace ATRIA.Application.Features.Messaging.Commands;

public record EditMessageCommand(Guid ConversationId, Guid MessageId, string Content) : IRequest<BaseResult<MessageResult>>;