namespace ATRIA.Application.Features.Messaging.Results;

// "Bu kişi bu sohbette şu mesaja kadar okudu".
// Özel sohbette karşı taraf tikleri maviye çevirir; kişinin kendi sekmeleri okunmamış rozetini söndürür.
public record ConversationReadMessage(Guid ConversationId, Guid UserId, long LastReadSequence);

// "Mert yazıyor". Angular 5 saniye gösterir; yeni mesaj gelmezse kendiliğinden kaybolur.
// Angular kendi Id'siyle gelen mesajı yok sayar (kendine "yazıyor" göstermez).
public record TypingMessage(Guid ConversationId, Guid UserId, string FirstName);

// Bir mesajın tepkileri değişti (eklendi/geri alındı): mesajın güncel tepki listesi
public record ReactionsChangedMessage(Guid ConversationId, Guid MessageId, IReadOnlyList<ReactionResult> Reactions);

// Bir mesaj sabitlendi ya da sabitlemesi kaldırıldı. Angular sabitler listesini yeniden ister.
public record PinsChangedMessage(Guid ConversationId, Guid MessageId, bool IsPinned, Guid ChangedById);

