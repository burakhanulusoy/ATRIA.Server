using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Entities;

namespace ATRIA.Application.Contracts.Persistence;

// Müdürün İşlem kaydı ekranının okuma sorguları. Şirket filtresi açık: sadece giriş yapanın şirketi
// (şirketsiz kayıtlar hiçbir sorguya düşmez). Yazma IAuditLogStore'da.
public interface IAuditLogReadService
{
    // Süzgece uyan kayıtların bir sayfası, yeniden eskiye; toplam sayıyla birlikte
    Task<(List<AuditLogListRow> Rows, int TotalCount)> GetPageAsync(AuditLogQueryFilter filter, int page, int pageSize, CancellationToken cancellationToken = default);

    // Tek kayıt, değişiklikler ve ek bilgilerle (ayrıntı paneli). Başka şirketin kaydı: null
    Task<AuditLog?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}