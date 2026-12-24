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
    IReadOnlyList<AssistantAction> Sources,   // Dolu ve Lines boşsa Title cevabın kendisidir, kalın yazılmaz
    AssistantSuggestion? Suggestion,
    string? Draft,                // Hazırlanan yazı, satırları korunur; altında "Kopyala" düğmesi durur
    string? Note,                 // Yazının altındaki küçük açıklama
    bool CanRate,                 // Altında 👍 ve 👎 görünür
    AssistantRating? Rating,      // Kişinin oyu; vermediyse boş
    DateTime SentAt,              // UTC
    bool IsRead);

public record AssistantMessagesResult(
    IReadOnlyList<AssistantMessageResult> Messages,   // Eskiden yeniye
    bool HasMore,
    string? Welcome,              // Sohbetin başına gelindiyse en üstte görünen karşılama
    AssistantAskState Asking);

// Yazı kutusu. CanAsk false ise kutunun yerinde ClosedTitle ve ClosedText yazar; hazır düğmeler yine çalışır.
// Quota: yapay zekâ çalışmıyorsa boş, yan paneldeki "Bugünkü soru hakkın" görünmez.
public record AssistantAskState(bool CanAsk, int MaxLength, string? ClosedTitle, string? ClosedText, AssistantDailyQuota? Quota);

// "26 soru kaldı, günde 30"
public record AssistantDailyQuota(int DailyLimit, int Left);

// Asking: soru sorulduktan sonraki durum (kalan hak)
public record AssistantAnswerResult(AssistantMessageResult Question, AssistantMessageResult Answer, AssistantAskState Asking);


// "Neler yapabilirim?" penceresindeki bir başlık
public record AssistantHelpTopic(string Title, IReadOnlyList<AssistantHelpExample> Examples);

// Question doluysa hazır düğmedir, haktan düşmez.
public record AssistantHelpExample(string Text, AssistantQuestion? Question = null)
{
    // "Bu yazıyı düzelt: …": hemen sorulmaz, yazı kutusuna gelir, kişi "…" yerini doldurur
    public bool NeedsInput
    {
        get { return Text.Contains('…'); }
    }
}