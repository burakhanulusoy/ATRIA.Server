using ATRIA.Domain.Entities;

namespace ATRIA.Application.Contracts.Persistence;

// Yapay zekâ masrafları: sadece ekleme ve okuma
public interface IAiUsageStore
{
    // Hemen kaydeder
    Task AddAndSaveAsync(AiUsageRecord record, CancellationToken cancellationToken = default);

    // Anahtar Id'si → toplam harcama (dolar)
    Task<IReadOnlyDictionary<Guid, decimal>> GetTotalsByKeyAsync(CancellationToken cancellationToken = default);
}