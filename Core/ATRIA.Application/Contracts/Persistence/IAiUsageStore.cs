using ATRIA.Domain.Entities;

namespace ATRIA.Application.Contracts.Persistence;

// Yapay zekâ masrafları: sadece ekleme ve okuma
public interface IAiUsageStore
{
    // Hemen kaydeder
    Task AddAndSaveAsync(AiUsageRecord record, CancellationToken cancellationToken = default);

    // Anahtar Id'si → toplam harcama (dolar)
    Task<IReadOnlyDictionary<Guid, decimal>> GetTotalsByKeyAsync(CancellationToken cancellationToken = default);



    // fromUtc'den bugüne toplam (dolar). companyId boşsa bütün harcama, uygulama sahibinin denemeleri dahil.
    Task<decimal> GetTotalAsync(Guid? companyId, DateTime fromUtc, CancellationToken cancellationToken = default);

    // Aralıktaki toplam ve harcama yapılan gün sayısı (Türkiye günü). Harcama olmayan günler sayılmaz.
    Task<(decimal Total, int DayCount)> GetSpentDaysAsync(Guid companyId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);

}