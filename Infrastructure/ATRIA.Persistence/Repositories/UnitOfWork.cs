using ATRIA.Application.Contracts.Persistence;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;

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


    public async Task ExecuteInTransactionAsync(Func<Task> operation, CancellationToken cancellationToken = default)
    {
        // 1) Transaction'ı aç. Bundan sonra bu context üzerinden yapılan her kayıt bu pakete girer.
        //    UserManager da AYNI AppDbContext'i kullanıyor (DI'da Scoped, bir istekte tek context),
        //    bu yüzden onun rol kayıtları da bu transaction'ın içinde.
        //    "await using": blok bitince transaction kapatılır (dispose).
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        // 2) Bize verilen işi çalıştır.
        await operation();

        // 3) Her şey yolunda gittiyse onayla: bütün değişiklikler birlikte kalıcı olur.
        await transaction.CommitAsync(cancellationToken);

        // Peki hata olursa? operation() içinde exception fırlarsa 3. satıra hiç gelinmez.
        // Commit edilmemiş transaction kapanırken (dispose) PostgreSQL bütün değişiklikleri KENDİSİ GERİ ALIR (rollback).
        // Exception da yukarı (GlobalExceptionHandler'a) gider, kullanıcı 500 alır; veri ise ilk haliyle kalır.
    }


    public async Task<T> ExecuteExclusivelyAsync<T>(string key, Func<Task<T>> operation, CancellationToken cancellationToken = default)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        // PostgreSQL'in kilidi (advisory lock): hiçbir satırı ya da tabloyu kilitlemez, sadece aynı anahtarı isteyen bekler.
        // Transaction bitince (onay, geri alma ya da API'nin çökmesi) kendiliğinden bırakılır, unutulan kilit kalmaz.
        await context.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))", cancellationToken);

        T result = await operation();
        await transaction.CommitAsync(cancellationToken);

        return result;
    }


}