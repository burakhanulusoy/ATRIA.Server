using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Messaging.Results;

// Sol menü: "Kanallar" ve "Özel mesajlar" iki ayrı bölüm (tasarımdaki gibi)
public class ConversationListResult
{
    public IReadOnlyList<ConversationItemResult> Channels { get; set; } = [];
    public IReadOnlyList<ConversationItemResult> Directs { get; set; } = [];   // 3. adımda dolacak
}

public class ConversationItemResult
{
    public Guid Id { get; set; }
    public ConversationType Type { get; set; }
    public string? Name { get; set; }                  // "yazilim-kati"
    public string? Description { get; set; }
    public Guid? DepartmentId { get; set; }
    public DateTime? LastMessageAt { get; set; }
    public string? LastMessageSenderName { get; set; }
    public string? LastMessagePreview { get; set; }    // İlk 80 karakter
    public int UnreadCount { get; set; }                // Rozet
    public bool IsMuted { get; set; }
    public bool IsPinned { get; set; }
    public bool CanWrite { get; set; }                  // false: mesaj kutusu yerine "Bu kanala müdür ve İK yazar"
    public DirectPartnerResult? OtherUser { get; set; }  // Özel sohbette karşı taraf (kanalda null)
}

// Özel sohbetin karşı tarafı: listedeki satır ve sohbet başlığı ("Elif Kaya · UI Tasarımcı · Müsait")
public class DirectPartnerResult
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? ProfilePhotoUrl { get; set; }
    public PresenceStatus Status { get; set; }
    public bool IsAccountClosed { get; set; }      // true: mesaj kutusu kapalı, "(ayrıldı)" yazar
}