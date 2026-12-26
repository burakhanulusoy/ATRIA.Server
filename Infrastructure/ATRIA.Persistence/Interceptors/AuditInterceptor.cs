using ATRIA.Domain.Entities;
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
    // Sadece async sürümü eziyoruz (override): bizim kodumuz hep SaveChangesAsync kullanır. Senkron SaveChanges'i sadece
    // ASP.NET kullanır, ortak anahtar tablosu için (DataProtectionKeys); o tabloya bu kurallar uygulanmaz.
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not null)
        {
            GuardAuditLogs(eventData.Context);   // İşlem kaydı değiştirilemez; önce bu kontrol
            GuardSupportMessages(eventData.Context);   // Destek mesajları da değiştirilemez (D1)
            GuardAiUsage(eventData.Context);           // Yapay zekâ masrafı da değiştirilemez
            var now = DateTime.UtcNow;   // Bütün kayıtlar aynı anı alsın diye bir kere okuyoruz
            ApplySoftDelete(eventData.Context, now);
            ApplyAuditTimes(eventData.Context, now);
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }


    // İşlem kaydı DEĞİŞMEZ: eklendikten sonra güncellenemez ve silinemez (soft delete'e de çevrilmez).
    // Kod içinde yanlışlıkla denense bile kaydetme durur ve hata fırlar; o istekteki diğer değişiklikler de yazılmaz.
    // Önce / sonra listesi ve ek bilgiler (JSON) da kayda dahil. Saklama süresi dolanlar ExecuteDelete ile silinir;
    // o yol SaveChanges'ten geçmediği için buraya hiç uğramaz.
    private static void GuardAuditLogs(DbContext context)
    {
        bool changed = context.ChangeTracker.Entries()
            .Any(e => (e.Entity is AuditLog || e.Entity is AuditLogChange || e.Entity is AuditLogDetail)
                      && (e.State == EntityState.Modified || e.State == EntityState.Deleted));

        if (changed)
        {
            throw new InvalidOperationException("İşlem kaydı değiştirilemez ve silinemez.");
        }
    }

    // Destek talebindeki mesajlar, iç notlar ve dosyalar gönderildikten sonra DEĞİŞMEZ (kim ne yazdı tartışması olmasın).
    // Saklama süresi dolan talepler ExecuteDelete ile silinir, buraya uğramaz.
    private static void GuardSupportMessages(DbContext context)
    {
        bool changed = context.ChangeTracker.Entries()
            .Any(e => (e.Entity is SupportMessage || e.Entity is SupportAttachment)
                      && (e.State == EntityState.Modified || e.State == EntityState.Deleted));

        if (changed)
        {
            throw new InvalidOperationException("Destek mesajı değiştirilemez ve silinemez.");
        }
    }

    // Yazılmış masraf sonradan DEĞİŞMEZ: fiyat ya da model değişse de eski tutarlar olduğu gibi kalır.
    private static void GuardAiUsage(DbContext context)
    {
        bool changed = context.ChangeTracker.Entries<AiUsageRecord>()
            .Any(e => e.State == EntityState.Modified || e.State == EntityState.Deleted);

        if (changed)
        {
            throw new InvalidOperationException("Yapay zekâ masraf kaydı değiştirilemez ve silinemez.");
        }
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