namespace ATRIA.Domain.Entities.Common;

// Oluşturulma ve güncellenme zamanı tutulan her şey bu arayüzü uygular.
// Persistence'taki interceptor kayıt kaydedilirken bu arayüze bakıp zamanları otomatik doldurur.
// Neden arayüz? AppUser, IdentityUser'dan türediği için BaseEntity'den türeyemez (C#'ta bir sınıf tek sınıftan türer).
// Arayüz sayesinde hem BaseEntity'den türeyenler hem AppUser aynı kuraldan geçer.
public interface IAuditableEntity
{
    DateTime CreatedAt { get; set; }    // UTC
    DateTime? UpdatedAt { get; set; }   // UTC, hiç güncellenmediyse boş
}