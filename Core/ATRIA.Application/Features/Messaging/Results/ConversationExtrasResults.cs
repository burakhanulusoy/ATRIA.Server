using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Messaging.Results;

// Sabitleme işleminin sonucu
public record PinStateResult(Guid MessageId, bool IsPinned, DateTime? PinnedAt);

// Sabit mesaj: mesajın kendisi + kim, ne zaman sabitledi
public class PinnedMessageResult
{
    public MessageResult Message { get; set; } = null!;
    public DateTime PinnedAt { get; set; }
    public Guid PinnedById { get; set; }
}

// Üye listesindeki kişi
public class ConversationMemberResult
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? ProfilePhotoUrl { get; set; }
    public PresenceStatus Status { get; set; }      // Anlık durum (Müsait, Uzakta, Çevrimdışı...)
}

// Paylaşılan dosya: dosya bilgisi + hangi mesajda (Angular tıklayınca o mesaja gidebilir)
public class SharedFileResult
{
    public Guid Id { get; set; }
    public Guid MessageId { get; set; }
    public long Sequence { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeInBytes { get; set; }
    public bool IsImage { get; set; }
    public string Url { get; set; } = string.Empty;   // 1 saat geçerli
    public DateTime CreatedAt { get; set; }
}

// Dosya sayfası. Sonraki sayfa için NextBeforeSequence aynen geri gönderilir.
public class SharedFilesPageResult
{
    public List<SharedFileResult> Files { get; set; } = [];
    public bool HasMore { get; set; }
    public long? NextBeforeSequence { get; set; }
}

// Kişiye özel sohbet ayarları
public record ConversationSettingsResult(bool IsMuted, bool IsPinned);