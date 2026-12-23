using ATRIA.Domain.Entities;

namespace ATRIA.Application.Contracts.Persistence;

// Yedek kodlar. Ekleme ve değişiklikler çağıranın kaydıyla yazılır; "kullanıldı" işareti doğrudan SQL'dir.
public interface IBackupCodeStore
{
    void AddRange(IEnumerable<BackupCode> codes);

    // Kişinin geçerli takımı: "Kaydettim" denmiş, iptal edilmemiş (kullanılanlar dahil). Takip edilen nesneler döner.
    Task<IReadOnlyList<BackupCode>> GetConfirmedAsync(Guid userId, CancellationToken cancellationToken = default);

    // Gösterilmiş ama "Kaydettim" denmemiş kodlar. Takip edilen nesneler döner.
    Task<IReadOnlyList<BackupCode>> GetPendingAsync(Guid userId, CancellationToken cancellationToken = default);

    // Kodu tek SQL ile kullanıldı yapar; aynı anda iki istek gelirse sadece biri true alır
    Task<bool> TryMarkUsedAsync(Guid id, DateTime nowUtc, CancellationToken cancellationToken = default);
}