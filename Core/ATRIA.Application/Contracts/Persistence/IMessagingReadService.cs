using ATRIA.Application.Contracts.Persistence.Models;

namespace ATRIA.Application.Contracts.Persistence;

// Mesajlaşmanın OKUMA sorguları. Hepsi tek SQL olarak çalışır; mesajlar belleğe toplu yüklenmez.
// Message ve ConversationMember CompanyEntity olduğu için şirket filtresi otomatik.
public interface IMessagingReadService
{
    // Her sohbetin en son sıra numarası (yoksa 0). "İlk karşılaşma" başlangıç noktası ve "okudum" sınırı için.
    Task<IReadOnlyDictionary<Guid, long>> GetLatestSequencesAsync(IReadOnlyCollection<Guid> conversationIds, CancellationToken cancellationToken = default);

    // Her sohbetin son mesajı (önizleme)
    Task<IReadOnlyList<LastMessageRow>> GetLastMessagesAsync(IReadOnlyCollection<Guid> conversationIds, CancellationToken cancellationToken = default);

    // Kişinin her sohbetteki okunmamış sayısı (kendi mesajları ve silinmiş mesajlar sayılmaz)
    Task<IReadOnlyDictionary<Guid, int>> GetUnreadCountsAsync(Guid userId, IReadOnlyCollection<Guid> conversationIds, CancellationToken cancellationToken = default);

    // Bir sayfa mesaj, eskiden yeniye sıralı.
    // clearedBeforeSequence: kişinin temizlediği nokta (ve öncesi gösterilmez). beforeSequence: "bundan öncekiler".
    Task<IReadOnlyList<MessageRow>> GetMessagesAsync(Guid conversationId, long clearedBeforeSequence, long? beforeSequence, int take, CancellationToken cancellationToken = default);

    Task<MessageRow?> GetMessageAsync(Guid messageId, CancellationToken cancellationToken = default);

    // Bu sıra numarasına kadar okumuş kişi sayısı (excludeUserId: mesajın göndereni sayılmaz)
    Task<int> CountSeenAsync(Guid conversationId, long sequence, Guid? excludeUserId, CancellationToken cancellationToken = default);

    // Verilen mesajların tepkileri (geri alınanlar hariç)
    Task<IReadOnlyList<ReactionRow>> GetReactionsAsync(IReadOnlyCollection<Guid> messageIds, CancellationToken cancellationToken = default);

    // Verilen mesajların dosyaları (silinmişler hariç)
    Task<IReadOnlyList<AttachmentRow>> GetAttachmentsAsync(IReadOnlyCollection<Guid> messageIds, CancellationToken cancellationToken = default);


    // Sohbetteki dosyalar, en yeniden eskiye. beforeSequence: bu mesajdan ÖNCEKİLER (sayfalama)
    Task<IReadOnlyList<SharedFileRow>> GetSharedFilesAsync(Guid conversationId, long clearedBefore, long? beforeSequence, int take, CancellationToken cancellationToken = default);


    // Sohbetteki dosyalar, en yeniden eskiye. beforeSequence: bu mesajdan ÖNCEKİLER (sayfalama)





}