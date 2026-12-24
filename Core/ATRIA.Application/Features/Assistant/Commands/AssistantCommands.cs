using ATRIA.Application.Base;
using ATRIA.Application.Features.Assistant.Models;
using ATRIA.Application.Features.Assistant.Results;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Assistant.Commands;

// Hepsi giriş yapan kişinin KENDİ sohbeti içindir: başka birinin Id'si hiçbir yerde alınmaz.

// İkisinden biri dolu: hazır düğme (Question) ya da yazılan soru (Text)
public record AskAssistantCommand(AssistantQuestion? Question, string? Text) : IRequest<BaseResult<AssistantAnswerResult>>;

// 👍 ya da 👎. Fikrini değiştirirse yeniden gönderilir.
public record RateAssistantAnswerCommand(Guid MessageId, AssistantRating? Rating) : IRequest<BaseResult<bool>>;

public record MarkAssistantReadCommand(long? Sequence) : IRequest<BaseResult<bool>>;

public record UpdateAssistantSettingsCommand(bool? IsMuted) : IRequest<BaseResult<bool>>;

public record ClearAssistantChatCommand : IRequest<BaseResult<bool>>;