using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Messaging.Results;

// Ekrandaki bir mesaj. Hem sayfa yanıtında hem canlı yayında (MessageCreated) aynı şekil.
public class MessageResult
{
    public Guid Id { get; set; }
    public Guid ConversationId { get; set; }
    public long Sequence { get; set; }
    public MessageKind Kind { get; set; }
    public MessageSenderResult? Sender { get; set; }     // Asistan mesajında null
    public string? Content { get; set; }                 // Silinmişse null ("Bu mesaj silindi")
    public bool IsRemoved { get; set; }
    public bool IsPinned { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? EditedAt { get; set; }              // Doluysa "(düzenlendi)"
    public ReplyPreviewResult? ReplyTo { get; set; }
    public IReadOnlyList<ReactionResult> Reactions { get; set; } = [];
    public IReadOnlyList<AttachmentResult> Attachments { get; set; } = [];
    public MessageCallResult? Call { get; set; }         // Arama notunda dolu (Kind = Call)

}

// Arama notu. Angular metni bakan kişiye göre yazar (14 Aralık 2026 kararı):
//   Completed: "Görüntülü görüşme · 12 dk" (iki tarafa)
//   Declined : arayana "Ahmet aramayı reddetti", aranana "Aramayı reddettiniz"
//   Missed   : arayana "Aradınız, cevap yok", aranana "Cevapsız görüntülü arama"
// Arayan = mesajın göndereni (sender) = CallerId.
public class MessageCallResult
{
    public Guid CallerId { get; set; }
    public CallOutcome Outcome { get; set; }
    public int DurationSeconds { get; set; }
}

public class MessageSenderResult
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? ProfilePhotoUrl { get; set; }
}

// Alıntı kutusu: "Atria Asistan · Sürüm cumaya ertelendi."
public class ReplyPreviewResult
{
    public Guid Id { get; set; }
    public string? SenderFirstName { get; set; }
    public string? Preview { get; set; }                 // İlk 100 karakter; silinmişse null ("Silinmiş mesaj")
    public bool IsRemoved { get; set; }
}

// Bir sayfa mesaj. HasMore: yukarı kaydırınca yüklenecek daha eski mesaj var mı?
public class MessagesPageResult
{
    public IReadOnlyList<MessageResult> Messages { get; set; } = [];
    public bool HasMore { get; set; }
    // Özel sohbet: karşı tarafın son okuduğu sıra numarası. Benim mesajım bundan küçük ya da eşitse "Okundu" (mavi tik).
    public long? PartnerLastReadSequence { get; set; }

    // Kanal: en son mesajı (gönderen hariç) kaç kişi gördü -> "6 kişi gördü". Sadece ilk sayfada hesaplanır.
    public int? LastMessageSeenCount { get; set; }
}



// "👍 4": emoji, kaç kişi, kimler. Angular UserIds'de kendi Id'sini görürse tepkiyi vurgular ("sen de verdin").
public class ReactionResult
{
    public string Emoji { get; set; } = string.Empty;
    public int Count { get; set; }
    public IReadOnlyList<Guid> UserIds { get; set; } = [];
}


// Mesajdaki dosya. Url 1 saat geçerli; süresi dolarsa Angular mesajları yeniden ister.
public class AttachmentResult
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeInBytes { get; set; }
    public bool IsImage { get; set; }        // true: sohbet içinde önizlenir
    public string Url { get; set; } = string.Empty;
}

// Yükleme adresi. Angular dosyayı bu adrese PUT eder (Content-Type başlığı aynı olmalı),
// sonra mesajı gönderirken UploadId'yi ekler.
public record UploadUrlResult(Guid UploadId, string UploadUrl, DateTime ExpiresAt);