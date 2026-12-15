using ATRIA.Domain.Entities;

namespace ATRIA.Application.Contracts.Persistence;

// Gece işinin yazma işlemleri. Hepsi doğrudan SQL (ExecuteDelete / ExecuteUpdate): satırlar GERÇEKTEN silinir
// (soft delete değil, KVKK) ve büyük tablolarda kayıtlar belleğe yüklenmez.
public interface IActivitySummaryStore
{
    // Şirketin o günkü özetlerini siler, yenilerini yazar (tek işlem). Aynı gün iki kez özetlenirse kopya oluşmaz.
    Task ReplaceDayAsync(Guid companyId, DateOnly date, IReadOnlyList<ActivityDailySummary> summaries, CancellationToken cancellationToken = default);

    // Company.ActivitySummarizedThrough = date
    Task MarkSummarizedThroughAsync(Guid companyId, DateOnly date, CancellationToken cancellationToken = default);

    // Saklama süresi dolanları siler: eventsBeforeUtc'den eski ham kayıtlar, summariesBefore'dan eski özetler
    Task<(int Events, int Summaries)> DeleteExpiredAsync(
        Guid companyId, DateTime eventsBeforeUtc, DateOnly summariesBefore, CancellationToken cancellationToken = default);
}