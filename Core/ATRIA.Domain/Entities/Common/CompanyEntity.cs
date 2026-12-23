namespace ATRIA.Domain.Entities.Common;

// Bir şirkete ait olan her kayıt bundan türer: departman, mesaj, toplantı, izin, görev...
// CompanyId sayesinde Persistence'ta her sorguya otomatik "sadece bu şirketin verisi" filtresi eklenir.
// Böylece bir şirket başka bir şirketin hiçbir kaydını göremez (şirket izolasyonu kuralı).
public abstract class CompanyEntity : BaseEntity
{
    // Kaydın ait olduğu şirket.
    public Guid CompanyId { get; set; }

    // Şirket nesnesi (navigation). Sadece Include ile yüklenince dolu gelir.
    public Company Company { get; set; } = null!;
}