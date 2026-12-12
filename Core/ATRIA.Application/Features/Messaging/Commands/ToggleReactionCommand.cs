using ATRIA.Application.Base;
using ATRIA.Application.Features.Messaging.Results;
using MediatR;

namespace ATRIA.Application.Features.Messaging.Commands;

// Tepki ver ya da geri al (aynı emojiye tekrar basmak geri alır). Dönüş: mesajın güncel tepkileri.
public record ToggleReactionCommand(Guid ConversationId, Guid MessageId, string Emoji) : IRequest<BaseResult<IReadOnlyList<ReactionResult>>>;