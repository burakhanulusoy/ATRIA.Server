namespace ATRIA.Domain.Entities;

// Destek mesajına eklenmiş görüntü ya da PDF. Dosyanın kendisi S3'te (support/...); burada bilgisi ve yolu.
public class SupportAttachment
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid MessageId { get; set; }
    public SupportMessage Message { get; set; } = null!;

    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeInBytes { get; set; }                     // S3'ten okunan gerçek boyut
    public string StorageKey { get; set; } = string.Empty;
}