using ATRIA.Application.Contracts.Persistence.Models;
using System.Net;

namespace ATRIA.Application.Contracts.Persistence;

// Güvenlik sayfası (Yönetim paneli Y2): BÜTÜN şirketlerin işlem kaydından sayılar. Sadece uygulama sahibinin ucu kullanır.
// Müdürün kendi şirketini gören ekranı ayrı: IAuditLogReadService. Aralıklar [fromUtc, toUtc).
public interface ISecurityMonitoringStore
{
    // Olay, şirket ve saat başına sayı (kartlar, grafik, "Şirketlere göre")
    Task<IReadOnlyList<SecurityHourlyRow>> GetHourlyCountsAsync(IReadOnlyCollection<string> eventCodes, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);

    // Olay başına toplam (önceki dönem). Hiç olmayan olay sözlükte bulunmaz.
    Task<IReadOnlyDictionary<string, int>> GetTotalsAsync(IReadOnlyCollection<string> eventCodes, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);

    // En çok olay çıkaran adresler, çoktan aza
    Task<IReadOnlyList<SecurityIpRow>> GetTopIpsAsync(IReadOnlyCollection<string> eventCodes, DateTime fromUtc, DateTime toUtc, int count, CancellationToken cancellationToken = default);

    // Bir adresin bu olaylardaki kırılımı
    Task<IReadOnlyList<SecurityIpActivityRow>> GetIpActivityAsync(IReadOnlyCollection<string> eventCodes, IPAddress ipAddress, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);

    // Kritik kayıtlar, en yeni önce, en fazla count
    Task<IReadOnlyList<SecurityCriticalRow>> GetCriticalRowsAsync(IReadOnlyCollection<string> eventCodes, DateTime fromUtc, DateTime toUtc, int count, CancellationToken cancellationToken = default);

    // Şirket adları
    Task<IReadOnlyDictionary<Guid, string>> GetCompanyNamesAsync(CancellationToken cancellationToken = default);
}