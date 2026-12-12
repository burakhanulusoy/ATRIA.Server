using ATRIA.Application.Base;
using ATRIA.Application.Features.Messaging.Results;
using MediatR;

namespace ATRIA.Application.Features.Messaging.Queries;

public record GetPinnedMessagesQuery(Guid ConversationId) : IRequest<BaseResult<List<PinnedMessageResult>>>;