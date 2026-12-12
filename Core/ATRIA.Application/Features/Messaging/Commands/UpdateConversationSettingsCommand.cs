using ATRIA.Application.Base;
using ATRIA.Application.Features.Messaging.Results;
using MediatR;

namespace ATRIA.Application.Features.Messaging.Commands;

// null olan ayar değişmez: { "isMuted": true } sadece sessize alır
public record UpdateConversationSettingsCommand(Guid ConversationId, bool? IsMuted, bool? IsPinned) : IRequest<BaseResult<ConversationSettingsResult>>;