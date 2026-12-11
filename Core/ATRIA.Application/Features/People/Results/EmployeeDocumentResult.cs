using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.People.Results;

// Belge listesindeki bir satır ("kimlik_onur_demirtas.pdf · 412 KB · Değiştir")
public class EmployeeDocumentResult
{
    public Guid Id { get; set; }
    public DocumentType Type { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeInBytes { get; set; }                   // Angular "412 KB" / "1,2 MB" biçimine çevirir
    public DateOnly? ExpiresOn { get; set; }                // Sağlık raporu: "45 günde bitiyor" uyarısı için
    public DateTime UploadedAt { get; set; }
    public string UploadedByName { get; set; } = string.Empty;
    public bool IsRequired { get; set; }
    public bool IsSpecialCategory { get; set; }             // "Özel nitelikli" rozeti
}