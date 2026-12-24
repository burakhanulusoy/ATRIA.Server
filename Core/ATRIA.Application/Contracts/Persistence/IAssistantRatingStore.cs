using ATRIA.Domain.Enums;

namespace ATRIA.Application.Contracts.Persistence;

// Asistan cevaplarına verilen 👍 ve 👎
public interface IAssistantRatingStore
{
    // Oy verilmemiş mesaj sonuçta yer almaz
    Task<IReadOnlyDictionary<Guid, AssistantRating>> GetAsync(IReadOnlyCollection<Guid> messageIds, CancellationToken cancellationToken = default);

    // Hemen kaydeder. Daha önce oy verildiyse değiştirir.
    Task SaveAsync(Guid companyId, Guid messageId, AssistantRating rating, CancellationToken cancellationToken = default);

    // BÜTÜN şirketlerin toplamı (şirket filtresi KAPALI): sadece uygulama sahibinin masraf sayfası kullanır
    Task<(int Liked, int Disliked)> CountAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);
}