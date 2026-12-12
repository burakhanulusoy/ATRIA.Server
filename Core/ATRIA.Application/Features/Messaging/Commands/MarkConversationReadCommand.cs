using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Messaging.Commands;

// "Bu sohbette şu sıra numarasına kadar okudum". Angular sohbet açıkken en alttaki mesajın numarasıyla gönderir.
public record MarkConversationReadCommand(Guid ConversationId, long Sequence) : IRequest<BaseResult<bool>>;