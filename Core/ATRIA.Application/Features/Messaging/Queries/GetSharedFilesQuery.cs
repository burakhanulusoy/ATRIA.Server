using ATRIA.Application.Base;
using ATRIA.Application.Features.Messaging.Results;
using MediatR;

namespace ATRIA.Application.Features.Messaging.Queries;

// BeforeSequence: önceki sayfanın NextBeforeSequence değeri (ilk sayfada null)
public record GetSharedFilesQuery(Guid ConversationId, long? BeforeSequence) : IRequest<BaseResult<SharedFilesPageResult>>;