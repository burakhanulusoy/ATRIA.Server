using ATRIA.Application.Contracts.Persistence;
using ATRIA.Persistence.Context;

namespace ATRIA.Persistence.Repositories;

// Bütün repository'ler AYNI AppDbContext'i kullanır (DI'da hepsi Scoped: bir istekte tek context).
// Bu yüzden UnitOfWork o context'e "kaydet" dediğinde, hangi repository'den gelmiş olursa olsun
// bütün notlar birlikte yazılır. Interceptor da tam bu anda devreye girer (CreatedAt, soft delete...).
public class UnitOfWork(AppDbContext context) : IUnitOfWork
{
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await context.SaveChangesAsync(cancellationToken);
    }
}