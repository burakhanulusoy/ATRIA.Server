using ATRIA.Application.Features.AuditLogs.Models;

namespace ATRIA.Application.Features.AuditLogs.Services;

// İşlem kaydına yazmanın TEK yolu. Handler'lar sadece bunu kullanır.
public interface IAuditLog
{
    // Kaydı ekler ama KAYDETMEZ: handler'ın kendi SaveChangesAsync'iyle birlikte yazılır.
    // Böylece işlem başarısız olursa kayıt da yazılmaz; kayıt yazılamazsa işlem de geri alınır (tek işlem).
    Task AddAsync(AuditEntry entry, CancellationToken cancellationToken = default);

    // Sadece OKUYAN işlemler için (belge açma, rapor indirme): ekler ve hemen kaydeder.
    // Kayıt yazılamazsa hata fırlar; çağıran dosyayı ya da linki vermez (KVKK: izi olmayan erişim olmasın).
    Task AddAndSaveAsync(AuditEntry entry, CancellationToken cancellationToken = default);
}