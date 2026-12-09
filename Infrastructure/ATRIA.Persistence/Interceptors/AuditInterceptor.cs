using ATRIA.Domain.Entities.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace ATRIA.Persistence.Interceptors;

// SaveChangesAsync her çağrıldığında, veritabanına yazmadan HEMEN ÖNCE araya girer:
//   1) Silinen kayıtları gerçekten silmez, soft delete'e çevirir (IsDeleted = true).
//   2) Yeni kayıtta CreatedAt'i, güncellenen kayıtta UpdatedAt'i doldurur.
// Böylece hiçbir handler'da "CreatedAt = ..." yazmayı unutma ihtimali kalmaz; kural tek yerde.
public class AuditInterceptor : SaveChangesInterceptor
{
    // Sadece async sürümü eziyoruz (override). EF Core 11'de senkron SaveChanges zaten hata verdiği için
    // senkron sürüm (SavingChanges) hiç çağrılmaz.
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not null)
        {
            var now = DateTime.UtcNow;   // Bütün kayıtlar aynı anı alsın diye bir kere okuyoruz
            ApplySoftDelete(eventData.Context, now);
            ApplyAuditTimes(eventData.Context, now);
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    // Silinmek üzere işaretlenen kayıtları "güncellenecek"e çevirir ve silindi bilgisini yazar.
    // Önce bu çalışıyor: silinen kayıt Modified olduğu için aşağıdaki adımda UpdatedAt de dolar (silme de bir değişikliktir).
    private static void ApplySoftDelete(DbContext context, DateTime now)
    {
        // ToList(): döngünün içinde kaydın durumunu değiştiriyoruz; listeyi önce kopyalamazsak
        // "koleksiyon değişti" hatası alırız.
        var deletedEntries = context.ChangeTracker.Entries<BaseEntity>()
                                    .Where(e => e.State == EntityState.Deleted)
                                    .ToList();

        foreach (var entry in deletedEntries)
        {
            entry.State = EntityState.Modified;
            entry.Entity.IsDeleted = true;
            entry.Entity.DeletedAt = now;
        }
    }

    // IAuditableEntity uygulayan HER şeyin (BaseEntity'den türeyenler + AppUser) zamanlarını doldurur.
    private static void ApplyAuditTimes(DbContext context, DateTime now)
    {
        foreach (var entry in context.ChangeTracker.Entries<IAuditableEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAt = now;
                    entry.Entity.UpdatedAt = null;   // Yeni kayıt hiç güncellenmedi
                    break;

                case EntityState.Modified:
                    // Güncellemede CreatedAt'e asla dokunulmasın; biri yanlışlıkla değiştirse bile veritabanına gitmez.
                    entry.Property(e => e.CreatedAt).IsModified = false;
                    entry.Entity.UpdatedAt = now;
                    break;
            }
        }
    }
}