using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Entities;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ATRIA.Persistence.Services;

// İşlem kaydı tablosu: sadece ekleme ve okuma. Güncelleme ve silmeyi AuditInterceptor zaten engelliyor.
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
}