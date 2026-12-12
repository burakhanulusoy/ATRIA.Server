using ATRIA.Domain.Entities.Common;

namespace ATRIA.Domain.Entities;

// Mesaja eklenmiş dosya. Dosyanın kendisi S3'te (chat/...); burada bilgisi ve yolu.
public class MessageAttachment : CompanyEntity
{
    public Guid MessageId { get; set; }
    public Message Message { get; set; } = null!;

    public string FileName { get; set; } = string.Empty;     // Kullanıcının dosya adı: "surum-notlari-v1.4.pdf"
    public string ContentType { get; set; } = string.Empty;
    public long SizeInBytes { get; set; }                     // S3'ten okunan GERÇEK boyut
    public string StorageKey { get; set; } = string.Empty;    // "chat/{şirket}/{sohbet}/{id}.pdf"
}