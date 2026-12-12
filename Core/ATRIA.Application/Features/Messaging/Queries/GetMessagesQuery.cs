using ATRIA.Application.Base;
using ATRIA.Application.Features.Messaging.Results;
using MediatR;

namespace ATRIA.Application.Features.Messaging.Queries;

// İlk açılış: BeforeSequence boş -> son 50 mesaj. Yukarı kaydırınca: BeforeSequence = ekrandaki en eski mesajın numarası.
public record GetMessagesQuery(Guid ConversationId, long? BeforeSequence, int? Take) : IRequest<BaseResult<MessagesPageResult>>;