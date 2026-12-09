namespace ATRIA.Domain.Entities.Common;

/// Bütün tabloların ortak alanları. Her entity doğrudan ya da CompanyEntity üzerinden bundan türer.
public abstract class BaseEntity : IAuditableEntity
{
    /// Kayıt kimliği. Guid v7 kullanıyoruz: zamana göre sıralı üretilir,
    /// bu yüzden PostgreSQL'de index'e sırayla eklenir ve rastgele Guid'den daha hızlıdır.
    public Guid Id { get; set; } = Guid.CreateVersion7();

    /// <summary>Oluşturulma zamanı (UTC). Persistence'taki interceptor otomatik doldurur.</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Son güncelleme zamanı (UTC). Kayıt hiç güncellenmediyse boş kalır.</summary>
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Soft delete: true ise kayıt silinmiş sayılır. Sorgularda görünmez ama veritabanında kalır
    /// (işlem kaydı ve geçmiş bozulmasın diye).
    /// </summary>
    public bool IsDeleted { get; set; }

    /// <summary>Silinme zamanı (UTC). Silinmediyse boş.</summary>
    public DateTime? DeletedAt { get; set; }
}