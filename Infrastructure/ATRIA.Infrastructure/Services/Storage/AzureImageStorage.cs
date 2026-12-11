using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Infrastructure.Options;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using Microsoft.Extensions.Options;

namespace ATRIA.Infrastructure.Services.Storage;

// IImageStorage'ın Azure Blob ile yazılmış hali.
// BlobServiceClient: Azure Storage hesabına bağlantı. ServiceRegistration'da bir kere oluşturuluyor (Singleton).
public class AzureImageStorage(BlobServiceClient blobServiceClient, IOptions<AzureBlobStorageOptions> options) : IImageStorage
{
    // ---------- PROFİL FOTOĞRAFLARI (kapalı container) ----------

    public async Task UploadProfilePhotoAsync(string blobName, Stream content, string contentType, CancellationToken cancellationToken = default)
    {
        BlobClient blobClient = GetProfilePhotosContainer().GetBlobClient(blobName);
        await UploadAsync(blobClient, content, contentType, cancellationToken);
    }

    public string GetProfilePhotoUrl(string blobName, TimeSpan validFor)
    {
        BlobClient blobClient = GetProfilePhotosContainer().GetBlobClient(blobName);

        // SAS (Shared Access Signature) = Azure'un imzalı linki. Sadece OKUMA izni, belirtilen süre kadar geçerli.
        // Bu da Azure'a istek atmaz; connection string'deki anahtarla bilgisayarımızda üretilir.
        Uri sasUri = blobClient.GenerateSasUri(BlobSasPermissions.Read, DateTimeOffset.UtcNow.Add(validFor));
        return sasUri.ToString();
    }

    public async Task DeleteProfilePhotoAsync(string blobName, CancellationToken cancellationToken = default)
    {
        // DeleteIfExists: dosya yoksa hata vermez.
        await GetProfilePhotosContainer().GetBlobClient(blobName).DeleteIfExistsAsync(cancellationToken: cancellationToken);
    }

    // ---------- ŞİRKET LOGOLARI (herkese açık container) ----------

    public async Task<string> UploadCompanyLogoAsync(string blobName, Stream content, string contentType, CancellationToken cancellationToken = default)
    {
        BlobClient blobClient = GetCompanyLogosContainer().GetBlobClient(blobName);
        await UploadAsync(blobClient, content, contentType, cancellationToken);

        // Container herkese açık (Blob seviyesi) olduğu için düz adres yeterli, imza gerekmez.
        return blobClient.Uri.ToString();
    }

    public async Task DeleteCompanyLogoAsync(string blobName, CancellationToken cancellationToken = default)
    {
        await GetCompanyLogosContainer().GetBlobClient(blobName).DeleteIfExistsAsync(cancellationToken: cancellationToken);
    }

    // ---------- YARDIMCILAR ----------

    private BlobContainerClient GetProfilePhotosContainer()
    {
        return blobServiceClient.GetBlobContainerClient(options.Value.ProfilePhotosContainer);
    }

    private BlobContainerClient GetCompanyLogosContainer()
    {
        return blobServiceClient.GetBlobContainerClient(options.Value.CompanyLogosContainer);
    }

    // Yükleme iki container'da da aynı: içerik türünü (image/png gibi) dosyaya yaz ki tarayıcı onu resim olarak göstersin.
    // Aynı ada tekrar yüklenirse üzerine yazar (fotoğraf değiştirme).
    private static async Task UploadAsync(BlobClient blobClient, Stream content, string contentType, CancellationToken cancellationToken)
    {
        var uploadOptions = new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = contentType }
        };

        await blobClient.UploadAsync(content, uploadOptions, cancellationToken);
    }
}