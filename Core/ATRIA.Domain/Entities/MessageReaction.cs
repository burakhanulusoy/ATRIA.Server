using ATRIA.Domain.Entities.Common;

namespace ATRIA.Domain.Entities;

// Bir kişinin bir mesaja verdiği tepki (👍). Aynı kişi aynı emojiyi bir kez verebilir; tekrar basınca geri alınır.
public class MessageReaction : CompanyEntity
{
    public Guid MessageId { get; set; }
    public Message Message { get; set; } = null!;

    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;

    // Bazı emojiler birden fazla karakterden oluşur (👍🏽 = el + ten rengi). Sınır validator'da.
    public string Emoji { get; set; } = string.Empty;
}