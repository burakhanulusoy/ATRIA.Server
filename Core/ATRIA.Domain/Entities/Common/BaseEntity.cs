namespace ATRIA.Domain.Entities.Common;

// Bütün tabloların ortak alanları. Her entity doğrudan ya da CompanyEntity üzerinden bundan türer.
public abstract class BaseEntity : IAuditableEntity
{
    // Kayıt kimliği. Guid v7 kullanıyoruz: zamana göre sıralı üretilir,
    // bu yüzden PostgreSQL'de index'e sırayla eklenir ve rastgele Guid'den daha hızlıdır.
    public Guid Id { get; set; } = Guid.CreateVersion7();

    // Oluşturulma zamanı (UTC). Persistence'taki interceptor otomatik doldurur.
    public DateTime CreatedAt { get; set; }

    // Son güncelleme zamanı (UTC). Kayıt hiç güncellenmediyse boş kalır.
    public DateTime? UpdatedAt { get; set; }

    // Soft delete: true ise kayıt silinmiş sayılır. Sorgularda görünmez ama veritabanında kalır
    // (işlem kaydı ve geçmiş bozulmasın diye).
    public bool IsDeleted { get; set; }

    // Silinme zamanı (UTC). Silinmediyse boş.
    public DateTime? DeletedAt { get; set; }
}