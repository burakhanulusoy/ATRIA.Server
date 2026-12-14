using ATRIA.Domain.Enums;

namespace ATRIA.Application.Contracts.Persistence.Models;

// Okuma servisinin döndürdüğü HAM satırlar. Metin şifreli olabilir (çözme handler'da, 3. adım);
// fotoğraf YOL olarak gelir (adrese çevirme AutoMapper'da). Persistence ne şifreyi ne Azure'u bilir.

public record MessageSenderRow(Guid Id, string FirstName, string LastName, string Title, string? ProfilePhotoPath);

public record ReplyPreviewRow(Guid Id, string? SenderFirstName, string Content, bool IsEncrypted, bool IsRemoved);

public record MessageRow(
    Guid Id,
    Guid ConversationId,
    long Sequence,
    MessageKind Kind,
    MessageSenderRow? Sender,
    string Content,
    bool IsEncrypted,
    DateTime CreatedAt,
    DateTime? EditedAt,
    bool IsRemoved,
    bool IsPinned,
    ReplyPreviewRow? ReplyTo,
    MessageCallRow? Call);

// Sohbet listesindeki önizleme: "Mert: Sürüm notlarını sabitledim..."
public record LastMessageRow(
    Guid ConversationId,
    long Sequence,
    string? SenderFirstName,
    string Content,
    bool IsEncrypted,
    bool IsRemoved,
        MessageKind Kind,
    DateTime CreatedAt,
    MessageCallRow? Call);


// Bir tepki satırı. Handler'da mesaja ve emojiye göre gruplanır.
public record ReactionRow(Guid MessageId, string Emoji, Guid UserId, DateTime CreatedAt);

public record AttachmentRow(Guid Id, Guid MessageId, string FileName, string ContentType, long SizeInBytes, string StorageKey);


public record SharedFileRow(Guid Id, Guid MessageId, long Sequence, string FileName, string ContentType, long SizeInBytes, string StorageKey, DateTime CreatedAt);

public record ConversationMemberRow(Guid Id, string FirstName, string LastName, string? ProfilePhotoPath, PresenceStatus ChosenStatus, AccountStatus Status);


// Arama notunun bilgisi (Kind = Call): kim aradı, sonuç, süre. Notun metnini Angular bakan kişiye göre yazar.
public record MessageCallRow(Guid CallerId, CallOutcome Outcome, int DurationSeconds);













