namespace ATRIA.Application.Contracts.Persistence;

// Süresi dolan mesajların sayılması ve GERÇEKTEN silinmesi (KVKK). Şirket elle verilir: gece işinde token yok.
// Kanal, özel sohbet ve arşivlenmiş departman kanalı dahildir. Mesaj metni hiç okunmaz.
public interface IMessageRetentionStore
{
    Task<MessageRetentionCounts> CountAsync(Guid companyId, DateTime createdBeforeUtc, CancellationToken cancellationToken = default);

    // En eski mesajlardan bir grup ve dosyalarının S3 yolları
    Task<ExpiredMessageBatch> GetBatchAsync(Guid companyId, DateTime createdBeforeUtc, int size, CancellationToken cancellationToken = default);

    // Tepkiler, dosya kayıtları ve mesajlar birlikte silinir. Bu mesajlara verilmiş yanıtlar kalır, sadece alıntısı düşer.
    Task DeleteAsync(IReadOnlyList<Guid> messageIds, CancellationToken cancellationToken = default);
}

public record MessageRetentionCounts(int Messages, int Files);

public record ExpiredMessageBatch(List<Guid> MessageIds, List<string> StorageKeys);