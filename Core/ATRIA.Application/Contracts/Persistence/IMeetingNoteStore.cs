using ATRIA.Application.Contracts.Persistence.Models;

namespace ATRIA.Application.Contracts.Persistence;

// Not almanın repository'ye sığmayan işleri: gerçekten silme ve bütün şirketlere bakma
public interface IMeetingNoteStore
{
    // Not alınan BÜTÜN toplantılar (şirket filtresi kapalı). Her biri kendi şirketinin kapsamında ayrıca açılır.
    Task<IReadOnlyList<LiveMeetingRef>> GetActiveMeetingsAsync(CancellationToken cancellationToken = default);

    // Toplantı bitti: "İstemiyorum" cevapları
    Task DeleteDeclinedAsync(Guid meetingId, CancellationToken cancellationToken = default);

    // Gece işi, bütün şirketler
    Task<int> DeleteDeclinedBeforeAsync(DateTime createdBeforeUtc, CancellationToken cancellationToken = default);
    Task<int> DeleteConsentsBeforeAsync(DateTime createdBeforeUtc, CancellationToken cancellationToken = default);


    // Saatlik iş, bütün şirketler: konuşması silindiği için artık çıkamayacak özetler "hazırlanıyor"da kalmasın
    Task FailUnfinishedSummariesBeforeAsync(DateTime createdBeforeUtc, CancellationToken cancellationToken = default);


}