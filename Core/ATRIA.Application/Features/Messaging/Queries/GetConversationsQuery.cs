using ATRIA.Application.Base;
using ATRIA.Application.Features.Messaging.Results;
using MediatR;

namespace ATRIA.Application.Features.Messaging.Queries;

public record GetConversationsQuery : IRequest<BaseResult<ConversationListResult>>;