using ATRIA.Domain.Entities;

namespace ATRIA.Application.Contracts.Persistence;

// İşlem kaydı tablosu. Generic repository kullanılmıyor: o BaseEntity ister ve Update/Delete verir;
// işlem kaydı ise sadece eklenir ve okunur.
public interface IAuditLogStore
{
    // Kaydı EF'e ekler; veritabanına çağıranın SaveChangesAsync'iyle birlikte gider (aynı işlem).
    void Add(AuditLog log);

    // Giriş yapanın şirketinin en yeni kayıtları (şirket filtresi açık). Şimdilik sadece /api/dev/audit-logs kullanıyor.
    Task<List<AuditLog>> GetLatestAsync(int count, CancellationToken cancellationToken = default);
}