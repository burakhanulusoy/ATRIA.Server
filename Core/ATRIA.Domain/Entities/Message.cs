using ATRIA.Domain.Entities.Common;
using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Entities;

public class Message : CompanyEntity
{
    public Guid ConversationId { get; set; }
    public Conversation Conversation { get; set; } = null!;

    // Veritabanının verdiği artan sıra numarası. Sayfalama, okunmamış sayısı ve temizleme bununla yapılır.
    public long Sequence { get; set; }

    public MessageKind Kind { get; set; } = MessageKind.User;

    // Gönderen. Asistan mesajında boş.
    public Guid? SenderId { get; set; }
    public AppUser? Sender { get; set; }

    // Metin. Özel sohbette ŞİFRELİ saklanır (IsEncrypted = true). Silinince boşaltılır.
    public string Content { get; set; } = string.Empty;
    public bool IsEncrypted { get; set; }

    // Yanıtlanan mesaj (alıntı)
    public Guid? ReplyToMessageId { get; set; }
    public Message? ReplyToMessage { get; set; }

    public DateTime? EditedAt { get; set; }        // "(düzenlendi)"

    // "Herkesten sil": satır KALIR ("Bu mesaj silindi" görünsün), metin ve dosyalar silinir.
    // Soft delete (IsDeleted) kullanılmaz; o satırı tamamen gizlerdi.
    public DateTime? RemovedAt { get; set; }
    public Guid? RemovedById { get; set; }         // Kendisi mi, yönetici mi sildi


    // Arama notuysa (Kind = Call) bağlı olduğu arama: sonuç ve süre buradan okunur
    public Guid? CallId { get; set; }
    public Call? Call { get; set; }


    public DateTime? PinnedAt { get; set; }        // Kanalda sabitlenmiş mesaj
    public Guid? PinnedById { get; set; }

    public ICollection<MessageReaction> Reactions { get; set; } = [];
    public ICollection<MessageAttachment> Attachments { get; set; } = [];

}