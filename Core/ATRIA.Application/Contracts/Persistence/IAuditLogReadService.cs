using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using System.Net;

namespace ATRIA.Application.Contracts.Persistence;

// Müdürün İşlem kaydı ekranının okuma sorguları. Şirket filtresi açık: sadece giriş yapanın şirketi
// (şirketsiz kayıtlar hiçbir sorguya düşmez). Yazma IAuditLogStore'da.
public interface IAuditLogReadService
{
    // Süzgece uyan kayıtların bir sayfası, yeniden eskiye; toplam sayıyla birlikte
    Task<(List<AuditLogListRow> Rows, int TotalCount)> GetPageAsync(AuditLogQueryFilter filter, int page, int pageSize, CancellationToken cancellationToken = default);

    // Tek kayıt, değişiklikler ve ek bilgilerle (ayrıntı paneli). Başka şirketin kaydı: null
    Task<AuditLog?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    // Süzgece uyan kayıt sayısı (Excel sınırı için)
    Task<int> CountAsync(AuditLogQueryFilter filter, CancellationToken cancellationToken = default);

    // Süzgece uyan BÜTÜN kayıtlar, değişiklikler ve ek bilgilerle, yeniden eskiye (Excel)
    Task<List<AuditLog>> GetForExportAsync(AuditLogQueryFilter filter, CancellationToken cancellationToken = default);

    // Bir dönemin kayıtları hafif hâliyle (kartlar ve grafikler), başarılı girişler HARİÇ. Kategori verilirse sadece o kategori.
    Task<List<AuditLogStatRow>> GetStatRowsAsync(DateTime fromUtc, DateTime toUtc, AuditCategory? category, CancellationToken cancellationToken = default);

    // Bir olayın dönemdeki sayısı (başarılı giriş sayısı için)
    Task<int> CountEventAsync(string eventCode, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);

    // Belli bir andan beri bu önemdeki en yeni kayıtlar, ek bilgileriyle (uyarı bandı)
    Task<List<AuditLog>> GetLatestBySeverityAsync(AuditSeverity severity, DateTime sinceUtc, int count, CancellationToken cancellationToken = default);

    // Bir adresten dönemde yazılan bir olayın en son zamanı; hiç yoksa null ("Sonra başarılı giriş")
    Task<DateTime?> GetLastTimeByIpAsync(string eventCode, IPAddress ipAddress, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);
}