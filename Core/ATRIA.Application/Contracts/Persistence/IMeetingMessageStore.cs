namespace ATRIA.Application.Contracts.Persistence;

// Toplantı sohbetini KALICI olarak silmek için (soft delete DEĞİL).
// Gizli toplantının sohbeti kaydedilmez: toplantı bitince satırlar veritabanından tamamen kalkar.
// Neden repository değil? IRepository.Delete soft delete yapar (satır kalır); burada satırın gerçekten gitmesi gerekiyor.
public interface IMeetingMessageStore
{
    Task DeleteAllAsync(Guid meetingId, CancellationToken cancellationToken = default);
}