using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Entities;

// Destek talebindeki bir mesaj ya da iç not. DEĞİŞMEZ: düzenlenmez ve silinmez (AuditInterceptor engeller).
public class SupportMessage
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid TicketId { get; set; }
    public SupportTicket Ticket { get; set; } = null!;

    public SupportMessageKind Kind { get; set; }

    // Yazan, yazdığı andaki adı ve ünvanıyla. Atria'nın cevabında ad "Atria Destek"tir, kişinin adı müşteriye gitmez.
    public Guid? AuthorId { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public string? AuthorTitle { get; set; }

    public string EncryptedContent { get; set; } = string.Empty;   // AES-256-GCM, talebin Id'sine bağlı. Sadece dosya gönderildiyse boş
    public DateTime SentAt { get; set; }                           // UTC

    public List<SupportAttachment> Attachments { get; set; } = [];
}