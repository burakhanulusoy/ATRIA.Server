namespace ATRIA.Application.Contracts.Persistence;

// Repository'lerin aldığı bütün notları (ekle/güncelle/sil) TEK SEFERDE veritabanına yazar.
// Tek transaction: ya hepsi kaydedilir ya hiçbiri. Dönen sayı: etkilenen satır sayısı.
// CancellationToken: kullanıcı isteği iptal ederse (sayfayı kapatırsa) kaydetmeyi de iptal edebilmek için.
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}