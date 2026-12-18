namespace ATRIA.Application.Contracts.Infrastructure;

// Token'daki damga özeti kişinin GÜNCEL damgasıyla aynı mı? Her istekte (JWT doğrulaması) ve her hub çağrısında sorulur.
// Kişi başına 1 dakika önbellek: her istekte veritabanına gidilmez. Damgayı değiştiren işlem Forget ile önbelleği siler,
// eski token'lar bir sonraki istekte düşer.
public interface ISessionStampValidator
{
    Task<bool> IsCurrentAsync(Guid userId, string? stampFingerprint, CancellationToken cancellationToken = default);

    void Forget(Guid userId);
}