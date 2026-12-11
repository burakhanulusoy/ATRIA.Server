namespace ATRIA.Application.Contracts.Infrastructure;

// Özlük belgeleri depolama (AWS S3). Bucket gizli ve şifreli; belge sadece süreli imzalı bağlantıyla açılır.
public interface IDocumentStorage
{
    // Belgeyi yükler, veritabanına yazılacak ANAHTARI (S3'teki yolu) döndürür.
    Task<string> UploadAsync(Guid companyId, Guid userId, Stream content, string contentType, CancellationToken cancellationToken = default);

    // 5 dakikalık imzalı bağlantı. fileName: tarayıcıda görünecek dosya adı (S3'teki ad GUID'li).
    Task<string> GetDownloadUrlAsync(string storageKey, string fileName, CancellationToken cancellationToken = default);

    Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default);
}