using ATRIA.Domain.Entities.Common;
using System.Linq.Expressions;

namespace ATRIA.Application.Contracts.Persistence;

// Her tablo için ortak okuma/yazma işlemleri.
// "where TEntity : BaseEntity" → sadece BaseEntity'den türeyen tablolarda kullanılabilir (Company, Department...).
// AppUser bu repository'yi KULLANMAZ; kullanıcı işleri Identity'nin UserManager'ı ile yapılır.
//
// includes: İlişkili tabloları birlikte yüklemek için (eager loading). Lazy loading olmadığı için
// bir departmanın yöneticisini görmek istiyorsak bunu AÇIKÇA söylememiz gerekir:
//     await _repository.GetByIdAsync(id, d => d.Manager);
// "params" sayesinde istediğin kadar include yazabilirsin ya da hiç yazmayabilirsin.
public interface IRepository<TEntity> where TEntity : BaseEntity
{
    // ---------- OKUMA ----------

    // Id ile tek kayıt. Bulamazsa null. Dönen kayıt TAKİP EDİLİR (tracked): üzerinde değişiklik yapıp kaydedebilirsin.
    Task<TEntity?> GetByIdAsync(Guid id, params Expression<Func<TEntity, object?>>[] includes);

    // Şarta uyan İLK kayıt. Bulamazsa null. Takip edilir.
    // Örnek: await _repository.GetFirstAsync(d => d.Floor == 3);
    Task<TEntity?> GetFirstAsync(Expression<Func<TEntity, bool>> filter, params Expression<Func<TEntity, object?>>[] includes);

    // Bütün kayıtlar (filtreler yine çalışır: silinmişler ve başka şirketler gelmez). Takip EDİLMEZ (sadece okuma).
    Task<List<TEntity>> GetAllAsync(params Expression<Func<TEntity, object?>>[] includes);

    // Şarta uyan bütün kayıtlar. Takip edilmez.
    // Örnek: await _repository.GetWhereAsync(d => d.Capacity > 5, d => d.Manager);
    Task<List<TEntity>> GetWhereAsync(Expression<Func<TEntity, bool>> filter, params Expression<Func<TEntity, object?>>[] includes);

    // Şarta uyan kayıt var mı? Kayıtları çekmeden sadece evet/hayır sorar (hızlı).
    // Örnek: "Bu katta departman var mı?" → await _repository.AnyAsync(d => d.Floor == 3);
    Task<bool> AnyAsync(Expression<Func<TEntity, bool>> filter);

    // Şarta uyan kaç kayıt var? Kayıtları çekmeden sayar.
    Task<int> CountAsync(Expression<Func<TEntity, bool>> filter);

    // ---------- YAZMA (veritabanına GİTMEZ, sadece not alır; kaydetmeyi UnitOfWork yapar) ----------

    void Add(TEntity entity);
    void Update(TEntity entity);
    void Delete(TEntity entity);   // Gerçekten silmez: interceptor soft delete'e çevirir
}