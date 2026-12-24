using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Contracts.Persistence;

// Atria Asistan sohbetleri. Her metot kişiyi AÇIKÇA alır: mesajları arka plan işleri de yazar, orada token yoktur.
public interface IAssistantMessageStore
{
    // Hesabı aktif mi, şirketi askıda değil mi? Değilse mesaj yazılmaz.
    Task<bool> CanReceiveAsync(Guid companyId, Guid userId, CancellationToken cancellationToken = default);

    // Hemen kaydeder (Sequence dolar)
    Task AddAndSaveAsync(AssistantMessage message, CancellationToken cancellationToken = default);

    // beforeSequence boşsa en yeniler. Sonuç eskiden yeniye sıralı.
    Task<List<AssistantMessage>> GetPageAsync(Guid userId, long? beforeSequence, int take, CancellationToken cancellationToken = default);

    // Kişinin kendi mesajı; başkasınınsa null
    Task<AssistantMessage?> FindAsync(Guid userId, Guid messageId, CancellationToken cancellationToken = default);

    Task<int> CountUnreadAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<AssistantMessage?> FindUnreadAsync(Guid userId, AssistantMessageKind kind, Guid aboutUserId, CancellationToken cancellationToken = default);

    // Kişi tam bu anda okuduysa mesaja dokunulmaz ve false döner
    Task<bool> UpdateContentIfUnreadAsync(Guid messageId, string content, CancellationToken cancellationToken = default);
    Task<bool> DeleteIfUnreadAsync(Guid messageId, CancellationToken cancellationToken = default);


    // Bu tarihten sonra gönderilmiş, bu türdeki mesajlar
    Task<List<AssistantMessage>> GetSinceAsync(Guid userId, AssistantMessageKind kind, DateTime createdSinceUtc, CancellationToken cancellationToken = default);

    // Okunmuş olsa da değiştirir (özet düzeltildi)
    Task UpdateContentAsync(Guid messageId, string content, CancellationToken cancellationToken = default);

    // Okunan mesaj sayısı
    Task<int> MarkReadAsync(Guid userId, long upToSequence, DateTime nowUtc, CancellationToken cancellationToken = default);

    // Gerçekten siler (soft delete değil)
    Task DeleteAllAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<int> DeleteOlderThanAsync(DateTime createdBeforeUtc, CancellationToken cancellationToken = default);
}