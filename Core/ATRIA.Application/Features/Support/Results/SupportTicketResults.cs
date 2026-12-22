using ATRIA.Application.Base;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Support.Results;

// ---------- MÜDÜR VE İK ----------

public record SupportTicketCreatedResult(Guid Id, string Number);

public class SupportTicketListResult
{
    // Sekmelerdeki sayılar (aramadan bağımsız)
    public int TotalCount { get; set; }
    public int OpenCount { get; set; }
    public int ResolvedCount { get; set; }

    public PagedResult<SupportTicketItemResult> Tickets { get; set; } = new();
}

public class SupportTicketItemResult
{
    public Guid Id { get; set; }
    public string Number { get; set; } = string.Empty;          // "D-2026-000148"
    public string Title { get; set; } = string.Empty;
    public SupportTopic Topic { get; set; }
    public string TopicText { get; set; } = string.Empty;
    public SupportPriority Priority { get; set; }
    public SupportTicketStatus Status { get; set; }
    public string StatusText { get; set; } = string.Empty;      // Bakana göre: "Atria cevaplayacak" / "Cevap bekliyor"
    public string OpenedByName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime LastActivityAt { get; set; }
    public bool HasUnreadReply { get; set; }                    // Mavi nokta; sadece talebi açan kişide true olur
}

public class SupportTicketDetailResult : SupportTicketItemResult
{
    public bool CanWrite { get; set; }                          // false: kapandı
    public DateTime? ReopensUntil { get; set; }                 // Çözüldüyse: bu ana kadar yazılırsa yeniden açılır
    public List<SupportMessageResult> Messages { get; set; } = [];   // Eskiden yeniye
}

public class SupportMessageResult
{
    public Guid Id { get; set; }
    public SupportMessageKind Kind { get; set; }                // InternalNote sadece uygulama sahibine gider
    public string AuthorName { get; set; } = string.Empty;
    public string? AuthorTitle { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
    public List<SupportAttachmentResult> Attachments { get; set; } = [];
}

// Url: 1 saat geçerli, S3 bağlantısı
public record SupportAttachmentResult(Guid Id, string FileName, string ContentType, bool IsImage, long SizeInBytes, string Url);