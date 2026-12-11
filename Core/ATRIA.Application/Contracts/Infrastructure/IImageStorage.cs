namespace ATRIA.Application.Contracts.Infrastructure;

// Resim depolama (Azure Blob). İki konteyner:
// - profile-photos: GİZLİ. Yol saklanır, imzalı (süreli) adresle gösterilir.
// - company-logos: HERKESE AÇIK. Logo giriş ekranında, oturum açmadan da görünür; adres saklanır.
public interface IImageStorage
{
    // Fotoğrafı yükler, veritabanına yazılacak YOLU döndürür.
    Task<string> UploadProfilePhotoAsync(Guid companyId, Guid userId, Stream content, string contentType, CancellationToken cancellationToken = default);

    // Yoldan 2 saatlik imzalı adres üretir. Yol boşsa null (fotoğraf yok, Angular baş harfleri gösterir).
    // Ağa çıkmaz: imza, hesap anahtarıyla bellekte hesaplanır. Bu yüzden senkron ve hızlı.
    string? GetProfilePhotoUrl(string? path);

    Task DeleteProfilePhotoAsync(string path, CancellationToken cancellationToken = default);

    // Logoyu yükler, herkese açık ADRESİ döndürür.
    Task<string> UploadCompanyLogoAsync(Guid companyId, Stream content, string contentType, CancellationToken cancellationToken = default);

    Task DeleteCompanyLogoAsync(string logoUrl, CancellationToken cancellationToken = default);

    // Logonun İÇERİĞİ (Excel/PDF gibi dosyalara gömmek için). Dosya yoksa null.
    Task<ImageFile?> DownloadCompanyLogoAsync(string logoUrl, CancellationToken cancellationToken = default);

}

// Bir resmin içeriği ve türü ("image/png"). Türüne bakılarak gömülüp gömülemeyeceğine karar verilir.
public record ImageFile(byte[] Content, string ContentType);