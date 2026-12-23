using ATRIA.Domain.Entities;

namespace ATRIA.Application.Contracts.Persistence;

// Güvenilen cihazlar. Ekleme ve değişiklikler çağıranın kaydıyla yazılır (IUnitOfWork ya da UserManager);
// temizlik doğrudan SQL'dir. Bütün sorgular kişiyle sınırlıdır: başkasının cihazı hiç dönmez.
public interface ITrustedDeviceStore
{
    void Add(TrustedDevice device);

    // Kişinin bu anahtara ait geçerli cihazı (kaldırılmamış, süresi dolmamış). Takip edilen nesne döner.
    Task<TrustedDevice?> FindActiveAsync(Guid userId, string tokenHash, DateTime nowUtc, CancellationToken cancellationToken = default);

    // Kişinin bütün geçerli cihazları, son kullanılan üstte. Takip edilen nesneler döner.
    Task<IReadOnlyList<TrustedDevice>> GetActiveAsync(Guid userId, DateTime nowUtc, CancellationToken cancellationToken = default);

    // Gece temizliği: beforeUtc'den önce süresi dolmuş ya da kaldırılmış olanları GERÇEKTEN siler
    Task<int> DeleteInactiveBeforeAsync(DateTime beforeUtc, CancellationToken cancellationToken = default);
}