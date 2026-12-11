using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Enums;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ATRIA.Persistence.Services;

public class UserReadService(AppDbContext context) : IUserReadService
{
    public async Task<int> CountSeatHoldersAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        // Veritabanında COUNT(*) olarak çalışır; kullanıcılar belleğe yüklenmez.
        // CompanyId koşulu ELLE yazıldı (AppUser'da şirket filtresi yok).
        return await context.Users
            .Where(u => u.CompanyId == companyId &&
                        (u.Status == AccountStatus.Active || u.Status == AccountStatus.PendingFirstLogin))
            .CountAsync(cancellationToken);
    }
}