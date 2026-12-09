namespace ATRIA.Domain.Entities.Common;

/// <summary>
/// Bir şirkete ait olan her kayıt bundan türer: departman, mesaj, toplantı, izin, görev...
/// CompanyId sayesinde Persistence'ta her sorguya otomatik "sadece bu şirketin verisi" filtresi eklenecek.
/// Böylece bir şirket başka bir şirketin hiçbir kaydını göremez (şirket izolasyonu kuralı).
/// </summary>
public abstract class CompanyEntity : BaseEntity
{
    /// <summary>Kaydın ait olduğu şirket.</summary>
    public Guid CompanyId { get; set; }

    /// <summary>Şirket nesnesi (navigation). Sadece Include ile yüklenince dolu gelir.</summary>
    public Company Company { get; set; } = null!;
}