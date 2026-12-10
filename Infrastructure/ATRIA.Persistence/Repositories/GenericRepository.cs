using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Entities.Common;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace ATRIA.Persistence.Repositories;

// IRepository'nin EF Core ile yazılmış hali. Her tablo için tek bir sınıf:
// DI, IRepository<Department> istendiğinde GenericRepository<Department> verir.
//
// ÖNEMLİ: Global filtreler (soft delete + şirket) burada da OTOMATİK çalışır. Repository'de
// "IsDeleted == false" ya da "CompanyId == ..." yazmamıza gerek yok; context.Set<TEntity>() zaten filtreli.
public class GenericRepository<TEntity>(AppDbContext context) : IRepository<TEntity> where TEntity : BaseEntity
{
    // Bu repository'nin çalıştığı tablo. Department için context.Set<Department>() = Departments tablosu.
    // (Generic repository "context.Departments" diyemez, çünkü hangi tablo olduğunu bilmiyor; Set<TEntity>() ile alır.
    //  DbContext'te konuştuğumuz konu buydu.)
    private DbSet<TEntity> Table
    {
        get { return context.Set<TEntity>(); }
    }

    // ---------- OKUMA ----------

    public async Task<TEntity?> GetByIdAsync(Guid id, params Expression<Func<TEntity, object?>>[] includes)
    {
        IQueryable<TEntity> query = ApplyIncludes(Table, includes);

        // FindAsync yerine FirstOrDefaultAsync: FindAsync include desteklemiyor.
        return await query.FirstOrDefaultAsync(e => e.Id == id);
    }

    public async Task<TEntity?> GetFirstAsync(Expression<Func<TEntity, bool>> filter, params Expression<Func<TEntity, object?>>[] includes)
    {
        IQueryable<TEntity> query = ApplyIncludes(Table, includes);

        return await query.FirstOrDefaultAsync(filter);
    }

    public async Task<List<TEntity>> GetAllAsync(params Expression<Func<TEntity, object?>>[] includes)
    {
        // AsNoTracking: sadece okuma; EF bu kayıtları izlemez, daha hızlı ve az bellek.
        IQueryable<TEntity> query = ApplyIncludes(Table.AsNoTracking(), includes);

        return await query.ToListAsync();
    }

    public async Task<List<TEntity>> GetWhereAsync(Expression<Func<TEntity, bool>> filter, params Expression<Func<TEntity, object?>>[] includes)
    {
        IQueryable<TEntity> query = ApplyIncludes(Table.AsNoTracking(), includes);

        return await query.Where(filter).ToListAsync();
    }

    public async Task<bool> AnyAsync(Expression<Func<TEntity, bool>> filter)
    {
        // SQL: SELECT EXISTS (SELECT 1 FROM ... WHERE ...) → kayıtları çekmez, sadece var/yok.
        return await Table.AnyAsync(filter);
    }

    public async Task<int> CountAsync(Expression<Func<TEntity, bool>> filter)
    {
        // SQL: SELECT COUNT(*) FROM ... WHERE ... → kayıtları çekmez, sadece sayar.
        return await Table.CountAsync(filter);
    }

    // ---------- YAZMA ----------
    // Bu üç metot ASYNC DEĞİL. Neden? Çünkü veritabanına GİTMİYORLAR.
    // Sadece EF'in ChangeTracker'ına etiket yapıştırıyorlar (Added / Modified / Deleted), yani "not alıyorlar".
    // Veritabanına giden tek an, UnitOfWork'ün SaveChangesAsync çağrısı; o async.
    // EF Core 11'in yasakladığı şey veritabanına giden senkron metotlar (SaveChanges, ToList, First, Find);
    // Add/Update/Remove bu yasağa girmez. ZenBlog'daki CreateAsync içinde AddAsync vardı; çalışır ama gereksiz:
    // AddAsync sadece özel Id üreticileri (veritabanına sorup Id alan) için var, biz Id'yi kendimiz (Guid v7) üretiyoruz.

    public void Add(TEntity entity)
    {
        Table.Add(entity);       // Etiket: Added → SaveChanges'te INSERT
    }

    public void Update(TEntity entity)
    {
        Table.Update(entity);    // Etiket: Modified → SaveChanges'te UPDATE
    }

    public void Delete(TEntity entity)
    {
        Table.Remove(entity);    // Etiket: Deleted → interceptor bunu Modified + IsDeleted = true yapar → UPDATE
    }

    // ---------- YARDIMCI ----------

    // Verilen include'ları sorguya tek tek ekler (eager loading).
    // Örnek: includes = [d => d.Manager, d => d.Users] → query.Include(d => d.Manager).Include(d => d.Users)
    private static IQueryable<TEntity> ApplyIncludes(IQueryable<TEntity> query, Expression<Func<TEntity, object?>>[] includes)
    {
        foreach (var include in includes)
        {
            query = query.Include(include);
        }

        return query;
    }
}