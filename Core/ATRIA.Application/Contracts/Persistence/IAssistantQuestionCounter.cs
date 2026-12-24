namespace ATRIA.Application.Contracts.Persistence;

// Kişinin günlük soru sayacı. Hepsi hemen yazılır (UnitOfWork beklemez): aynı anda gelen sorular sınırı aşamasın.
public interface IAssistantQuestionCounter
{
    Task<int> GetAsync(Guid userId, DateOnly day, CancellationToken cancellationToken = default);

    // Sınırın altındaysa bir artırır ve true döner; sınır dolduysa dokunmaz
    Task<bool> TryIncrementAsync(Guid companyId, Guid userId, DateOnly day, int limit, CancellationToken cancellationToken = default);

    // Cevap verilemedi: soru haktan düşmesin
    Task DecrementAsync(Guid userId, DateOnly day);

    // Gece işi, bütün şirketler. Gerçekten siler.
    Task<int> DeleteBeforeAsync(DateOnly day, CancellationToken cancellationToken = default);
}