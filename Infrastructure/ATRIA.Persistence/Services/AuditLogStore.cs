using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Entities;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ATRIA.Persistence.Services;

// İşlem kaydı tablosu: sadece ekleme ve okuma. Güncelleme ve silmeyi AuditInterceptor zaten engelliyor.
// (YENİ) Tek istisna saklama süresi dolanların silinmesi: ExecuteDeleteAsync doğrudan SQL'dir, SaveChanges'ten
// (yani interceptor'dan) geçmez; satırlar gerçekten silinir (KVKK). Şirket elle verilir, filtreler kapatılır.
public class AuditLogStore(AppDbContext context) : IAuditLogStore
{
    public void Add(AuditLog log)
    {
        context.AuditLogs.Add(log);
    }

    public async Task<List<AuditLog>> GetLatestAsync(int count, CancellationToken cancellationToken = default)
    {
        // Şirket filtresi açık: sadece giriş yapanın şirketi. Numara sırası kayıt sırasıdır.
        return await context.AuditLogs
            .AsNoTracking()
            .OrderByDescending(a => a.Number)
            .Take(count)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> DeleteExpiredAsync(Guid companyId, DateTime beforeUtc, CancellationToken cancellationToken = default)
    {
        return await context.AuditLogs
            .IgnoreQueryFilters()
            .Where(a => a.CompanyId == companyId && a.OccurredAt < beforeUtc)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<int> DeleteExpiredUnownedAsync(DateTime beforeUtc, CancellationToken cancellationToken = default)
    {
        return await context.AuditLogs
            .IgnoreQueryFilters()
            .Where(a => a.CompanyId == null && a.OccurredAt < beforeUtc)
            .ExecuteDeleteAsync(cancellationToken);
    }
}