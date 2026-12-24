using ATRIA.Application.Features.Assistant.Models;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Assistant.Results;

// Sohbet listesindeki "Atria Asistan" satırı
public record AssistantSummaryResult(
    int UnreadCount,
    string? LastMessageTitle,     // Hiç mesaj yoksa boş
    DateTime? LastMessageAt,
    bool IsMuted);

public record AssistantMessageResult(
    Guid Id,
    long Sequence,
    AssistantMessageKind Kind,
    string Title,
    string? Text,
    IReadOnlyList<AssistantLine> Lines,
    AssistantAction? Action,
    IReadOnlyList<AssistantAction> Sources,   // Doluysa toplantı cevabıdır: Title cevabın kendisidir, kalın yazılmaz
    AssistantSuggestion? Suggestion,
    DateTime SentAt,              // UTC
    bool IsRead);

public record AssistantMessagesResult(
    IReadOnlyList<AssistantMessageResult> Messages,   // Eskiden yeniye
    bool HasMore,
    string? Welcome,              // Sohbetin başına gelindiyse en üstte görünen karşılama
    AssistantAskState Asking);

// Yazı kutusu. CanAsk false ise kutunun yerinde ClosedTitle ve ClosedText yazar; hazır düğmeler yine çalışır.
public record AssistantAskState(bool CanAsk, int MaxLength, string? ClosedTitle, string? ClosedText);

public record AssistantAnswerResult(AssistantMessageResult Question, AssistantMessageResult Answer);