using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Domain.Entities;

namespace ATRIA.Application.Features.AuditLogs.Services;

// İşlem kaydına yazmanın TEK yolu. Handler'lar sadece bunu kullanır.
public interface IAuditLog
{
    // Kaydı ekler ama KAYDETMEZ: handler'ın kendi SaveChangesAsync'iyle birlikte yazılır.
    // Böylece işlem başarısız olursa kayıt da yazılmaz; kayıt yazılamazsa işlem de geri alınır (tek işlem).
    // Eklenen kaydı döner: kayıt numarası (Number) kaydedildikten SONRA dolar (P8'in bildirim numarası).
    Task<AuditLog> AddAsync(AuditEntry entry, CancellationToken cancellationToken = default);
    // Sadece OKUYAN işlemler için (belge açma, rapor indirme): ekler ve hemen kaydeder.
    // Kayıt yazılamazsa hata fırlar; çağıran dosyayı ya da linki vermez (KVKK: izi olmayan erişim olmasın).
    Task<AuditLog> AddAndSaveAsync(AuditEntry entry, CancellationToken cancellationToken = default);
}