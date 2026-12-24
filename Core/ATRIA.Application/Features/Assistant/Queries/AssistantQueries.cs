using ATRIA.Application.Base;
using ATRIA.Application.Features.Assistant.Results;
using MediatR;

namespace ATRIA.Application.Features.Assistant.Queries;

public record GetAssistantSummaryQuery : IRequest<BaseResult<AssistantSummaryResult>>;

// İlk açılış: BeforeSequence boş. Yukarı kaydırınca: ekrandaki en eski mesajın numarası.
public record GetAssistantMessagesQuery(long? BeforeSequence, int? Take) : IRequest<BaseResult<AssistantMessagesResult>>;



public record GetAssistantHelpQuery : IRequest<BaseResult<IReadOnlyList<AssistantHelpTopic>>>;