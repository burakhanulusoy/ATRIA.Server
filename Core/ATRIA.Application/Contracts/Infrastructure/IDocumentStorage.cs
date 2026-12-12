namespace ATRIA.Application.Contracts.Infrastructure;

// Belge depolama (AWS S3). Bucket gizli ve şifreli; belge sadece süreli imzalı bağlantıyla açılır.
// Özlük belgeleri ve izin belgeleri bu servisi kullanır.
public interface IDocumentStorage
{
    // Özlük belgesi: "şirket/kullanıcı/" klasörüne yükler, S3 anahtarını döndürür.
    Task<string> UploadAsync(Guid companyId, Guid userId, Stream content, string contentType, CancellationToken cancellationToken = default);

    // Verilen klasöre yükler (örn. "leaves/şirket/talep"), S3 anahtarını döndürür.
    Task<string> UploadToFolderAsync(string folder, Stream content, string contentType, CancellationToken cancellationToken = default);

    // 5 dakikalık imzalı bağlantı. fileName: tarayıcıda görünecek dosya adı (S3'teki ad GUID'li).
    Task<string> GetDownloadUrlAsync(string storageKey, string fileName, CancellationToken cancellationToken = default);

    Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default);
}