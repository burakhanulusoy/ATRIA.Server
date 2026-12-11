namespace ATRIA.Application.Contracts.Persistence;

// Repository'lerin aldığı bütün notları (ekle/güncelle/sil) TEK SEFERDE veritabanına yazar.
// Tek transaction: ya hepsi kaydedilir ya hiçbiri. Dönen sayı: etkilenen satır sayısı.
// CancellationToken: kullanıcı isteği iptal ederse (sayfayı kapatırsa) kaydetmeyi de iptal edebilmek için.
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    // YENİ: Verilen işlemi TEK bir transaction içinde çalıştırır.
    // İşlemin içindeki bütün kayıtlar (UserManager'ın kendi kayıtları dahil) ya birlikte kalıcı olur ya birlikte geri alınır.
    // Kullanım:
    //     await unitOfWork.ExecuteInTransactionAsync(async () =>
    //     {
    //         ... birden çok kayıt işlemi ...
    //     }, cancellationToken);
    Task ExecuteInTransactionAsync(Func<Task> operation, CancellationToken cancellationToken = default);
}