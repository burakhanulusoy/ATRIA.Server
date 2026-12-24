using ATRIA.Application.Contracts.Persistence.Models;

namespace ATRIA.Application.Contracts.Persistence;

// Sabah özetinin sorguları. Şirket ELLE verilir: iş token'sız çalışır.
public interface IMorningSummaryStore
{
    // Bugün için işaretler. Daha önce işaretlendiyse false: aynı anda iki iş çalışsa da özet tek kez gider.
    Task<bool> TryMarkSentAsync(Guid companyId, DateOnly today, CancellationToken cancellationToken = default);

    // Şirketin aktif çalışanları, ada göre sıralı
    Task<IReadOnlyList<MorningRecipientRow>> GetRecipientsAsync(Guid companyId, CancellationToken cancellationToken = default);

    // Ayrılmamış çalışanların bu güne kadar bitecek (ya da bitmiş) sağlık raporları ve belirli süreli sözleşmeleri, tarihe göre sıralı
    Task<IReadOnlyList<ExpiringDocumentRow>> GetExpiringDocumentsAsync(Guid companyId, DateOnly until, CancellationToken cancellationToken = default);
}