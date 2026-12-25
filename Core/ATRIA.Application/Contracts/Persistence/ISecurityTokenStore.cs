using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Contracts.Persistence;

// Tek kullanımlık güvenlik biletleri. Ekleme ve değişiklikler IUnitOfWork.SaveChangesAsync ile (ya da aynı DbContext'i
// kullanan UserManager'ın kaydıyla) yazılır; toplu iptal ve temizlik doğrudan SQL'dir.
public interface ISecurityTokenStore
{
    void Add(SecurityToken token);

    // Özeti tutan, bu amaçtaki, kullanılmamış, iptal edilmemiş ve süresi dolmamış bilet. Takip edilen nesne döner.
    Task<SecurityToken?> GetValidAsync(string tokenHash, SecurityTokenPurpose purpose, DateTime nowUtc, CancellationToken cancellationToken = default);

    // Kişinin bu amaçtaki açık biletlerini iptal eder (yeni bilet eskisini geçersiz kılar)
    Task RevokeActiveAsync(Guid userId, SecurityTokenPurpose purpose, DateTime nowUtc, CancellationToken cancellationToken = default);

    // Gece temizliği: süresi beforeUtc'den önce dolmuş biletleri GERÇEKTEN siler
    Task<int> DeleteExpiredBeforeAsync(DateTime beforeUtc, CancellationToken cancellationToken = default);


    // Gece temizliği: süresi beforeUtc'den önce dolmuş oturum anahtarlarını (refresh token) GERÇEKTEN siler
    Task<int> DeleteExpiredRefreshTokensAsync(DateTime beforeUtc, CancellationToken cancellationToken = default);




}