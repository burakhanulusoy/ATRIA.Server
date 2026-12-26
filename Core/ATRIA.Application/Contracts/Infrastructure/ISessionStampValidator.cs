namespace ATRIA.Application.Contracts.Infrastructure;

// Token'daki damga özeti kişinin GÜNCEL damgasıyla aynı mı? Her istekte (JWT doğrulaması) ve her hub çağrısında sorulur.
// Kişi başına 1 dakika önbellek: her istekte veritabanına gidilmez. Önbellek bütün API'lerde ortak (ISharedStore): damgayı
// değiştiren işlem ForgetAsync ile siler, eski token'lar hangi API'ye giderse gitsin bir sonraki istekte düşer.
public interface ISessionStampValidator
{
    Task<bool> IsCurrentAsync(Guid userId, string? stampFingerprint, CancellationToken cancellationToken = default);

    Task ForgetAsync(Guid userId);
}