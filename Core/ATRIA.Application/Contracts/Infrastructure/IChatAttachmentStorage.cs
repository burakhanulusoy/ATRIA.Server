namespace ATRIA.Application.Contracts.Infrastructure;

// Sohbet dosyaları için S3 işlemleri. Belgelerden (IDocumentStorage) ayrı: burada dosya API'den GEÇMEZ,
// tarayıcı doğrudan S3'e yükler; API sadece adres verir, sonra kontrol edip taşır.
public interface IChatAttachmentStorage
{
    // Tarayıcının doğrudan yükleyeceği imzalı adres (PUT). Content-Type imzaya dahil: tarayıcı aynısını göndermeli.
    Task<string> CreateUploadUrlAsync(string key, string contentType, TimeSpan validFor);

    // Dosya var mı, gerçek boyutu ne? Yoksa null.
    Task<StoredObjectInfo?> GetInfoAsync(string key, CancellationToken cancellationToken = default);

    // Dosyanın ilk baytları (imza kontrolü için). Dosyanın tamamı indirilmez.
    Task<byte[]> ReadHeaderAsync(string key, int byteCount, CancellationToken cancellationToken = default);

    // Geçici klasörden kalıcıya taşı (S3 içinde kopyala + sil; veri API'den geçmez)
    Task MoveAsync(string sourceKey, string destinationKey, CancellationToken cancellationToken = default);

    Task DeleteAsync(string key, CancellationToken cancellationToken = default);

    // Görüntüleme/indirme bağlantısı
    Task<string> GetDownloadUrlAsync(string key, string fileName, TimeSpan validFor);
}

public record StoredObjectInfo(long SizeInBytes);