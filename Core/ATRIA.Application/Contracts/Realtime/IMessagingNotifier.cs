using ATRIA.Application.Features.Messaging.Results;

namespace ATRIA.Application.Contracts.Realtime;

// Mesajlaşmanın canlı yayın yolu (uygulaması API'de).
public interface IMessagingNotifier
{
    Task MessageCreatedAsync(MessageAudience audience, MessageResult message);

    Task ConversationReadAsync(MessageAudience audience, ConversationReadMessage message);
    Task UserTypingAsync(MessageAudience audience, TypingMessage message);

    Task MessageUpdatedAsync(MessageAudience audience, MessageResult message);
    Task ReactionsChangedAsync(MessageAudience audience, ReactionsChangedMessage message);
    Task PinsChangedAsync(MessageAudience audience, PinsChangedMessage message);
}

// Mesajı kim alacak? UserIds null ise şirketin TAMAMI (genel kanal), doluysa sadece bu kişiler.
public record MessageAudience(Guid CompanyId, IReadOnlyList<Guid>? UserIds);