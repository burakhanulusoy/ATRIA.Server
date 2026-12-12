using ATRIA.Application.Base;
using ATRIA.Application.Features.Messaging.Results;
using MediatR;

namespace ATRIA.Application.Features.Messaging.Queries;

public record GetConversationMembersQuery(Guid ConversationId) : IRequest<BaseResult<List<ConversationMemberResult>>>;