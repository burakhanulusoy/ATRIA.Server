namespace ATRIA.Application.Contracts.Persistence;

// Repository'lerin aldığı bütün notları (ekle/güncelle/sil) TEK SEFERDE veritabanına yazar.
// Tek transaction: ya hepsi kaydedilir ya hiçbiri. Dönen sayı: etkilenen satır sayısı.
// CancellationToken: kullanıcı isteği iptal ederse (sayfayı kapatırsa) kaydetmeyi de iptal edebilmek için.
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    // Verilen işlemi TEK bir transaction içinde çalıştırır.
    // İşlemin içindeki bütün kayıtlar (UserManager'ın kendi kayıtları dahil) ya birlikte kalıcı olur ya birlikte geri alınır.
    // Kullanım:
    //     await unitOfWork.ExecuteInTransactionAsync(async () =>
    //     {
    //         ... birden çok kayıt işlemi ...
    //     }, cancellationToken);
    Task ExecuteInTransactionAsync(Func<Task> operation, CancellationToken cancellationToken = default);




    // Aynı anahtarla gelen işlemleri SIRAYA sokar: ikincisi, birincisi kaydedip bitene kadar bekler. Hangi API'ye geldikleri
    // fark etmez, farklı anahtarlar birbirini beklemez. "Önce bak, uygunsa yaz" işlerinde (bakiye) BAKMAK da işlemin içinde olmalı.
    // operation tek transaction'da çalışır; ExecuteInTransactionAsync'in içinden çağrılmaz.
    Task<T> ExecuteExclusivelyAsync<T>(string key, Func<Task<T>> operation, CancellationToken cancellationToken = default);


}