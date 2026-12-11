using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Infrastructure.Options;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using Microsoft.Extensions.Options;

namespace ATRIA.Infrastructure.Services.Storage;

// IImageStorage'ın Azure Blob Storage ile yazılmış hali.
public class AzureImageStorage(BlobServiceClient blobServiceClient, IOptions<AzureBlobStorageOptions> storageOptions) : IImageStorage
{
    // ================== PROFİL FOTOĞRAFI ==================
    public async Task<string> UploadProfilePhotoAsync(Guid companyId, Guid userId, Stream content, string contentType, CancellationToken cancellationToken = default)
    {
        // Yol: şirket/kullanıcı/yeni-id.uzantı
        // Şirket klasörü: bir şirket silinirse bütün dosyaları tek klasörden bulunur.
        // Her yüklemede yeni id: tarayıcı önbelleğindeki eski fotoğraf görünmez, eski imzalı adresler de yeni dosyayı açamaz.
        string path = $"{companyId}/{userId}/{Guid.CreateVersion7()}{GetExtension(contentType)}";

        await UploadAsync(GetProfilePhotosContainer(), path, content, contentType, cancellationToken);
        return path;
    }

    public string? GetProfilePhotoUrl(string? path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return null;
        }

        BlobClient blobClient = GetProfilePhotosContainer().GetBlobClient(path);

        // SAS (Shared Access Signature): sadece OKUMA izni olan, süresi dolunca çalışmayan imzalı adres.
        // Bağlantı cümlesindeki hesap anahtarıyla imzalanır; Azure'a istek atılmaz.
        Uri sasUri = blobClient.GenerateSasUri(BlobSasPermissions.Read, DateTimeOffset.UtcNow.Add(FileLimits.PhotoLinkLifetime));
        return sasUri.ToString();
    }

    public async Task DeleteProfilePhotoAsync(string path, CancellationToken cancellationToken = default)
    {
        // DeleteIfExists: dosya zaten yoksa hata vermez
        await GetProfilePhotosContainer().GetBlobClient(path).DeleteIfExistsAsync(cancellationToken: cancellationToken);
    }

    // ================== ŞİRKET LOGOSU ==================
    public async Task<string> UploadCompanyLogoAsync(Guid companyId, Stream content, string contentType, CancellationToken cancellationToken = default)
    {
        string path = $"{companyId}/{Guid.CreateVersion7()}{GetExtension(contentType)}";
        BlobContainerClient container = GetCompanyLogosContainer();

        await UploadAsync(container, path, content, contentType, cancellationToken);

        // Konteyner herkese açık: dosyanın düz adresi doğrudan açılır, imza gerekmez
        return container.GetBlobClient(path).Uri.ToString();
    }

    public async Task DeleteCompanyLogoAsync(string logoUrl, CancellationToken cancellationToken = default)
    {
        // Adresin içinden dosya yolunu çıkar: https://hesap.blob.core.windows.net/company-logos/{yol}
        var uriBuilder = new BlobUriBuilder(new Uri(logoUrl));
        await GetCompanyLogosContainer().GetBlobClient(uriBuilder.BlobName).DeleteIfExistsAsync(cancellationToken: cancellationToken);
    }

    // ================== ORTAK ==================
    private static async Task UploadAsync(BlobContainerClient container, string path, Stream content, string contentType, CancellationToken cancellationToken)
    {
        BlobClient blobClient = container.GetBlobClient(path);

        // ContentType verilmezse tarayıcı dosyayı resim olarak göstermez, indirmeye çalışır
        var uploadOptions = new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = contentType }
        };

        await blobClient.UploadAsync(content, uploadOptions, cancellationToken);
    }

    private BlobContainerClient GetProfilePhotosContainer()
    {
        return blobServiceClient.GetBlobContainerClient(storageOptions.Value.ProfilePhotosContainer);
    }

    private BlobContainerClient GetCompanyLogosContainer()
    {
        return blobServiceClient.GetBlobContainerClient(storageOptions.Value.CompanyLogosContainer);
    }

    // Dosya uzantısı içerik türünden belirlenir; kullanıcının verdiği dosya adına güvenmiyoruz
    private static string GetExtension(string contentType)
    {
        if (contentType == "image/jpeg")
        {
            return ".jpg";
        }

        if (contentType == "image/png")
        {
            return ".png";
        }

        if (contentType == "image/svg+xml")
        {
            return ".svg";
        }

        throw new ArgumentException($"Desteklenmeyen resim türü: {contentType}", nameof(contentType));
    }

    public async Task<ImageFile?> DownloadCompanyLogoAsync(string logoUrl, CancellationToken cancellationToken = default)
    {
        // Adresin içinden dosya yolunu çıkar (silmedeki gibi)
        var uriBuilder = new BlobUriBuilder(new Uri(logoUrl));
        BlobClient blobClient = GetCompanyLogosContainer().GetBlobClient(uriBuilder.BlobName);

        if (!await blobClient.ExistsAsync(cancellationToken))
        {
            return null;
        }

        // DownloadContentAsync: dosyanın tamamını belleğe indirir (logo küçük, en fazla 10 MB)
        var response = await blobClient.DownloadContentAsync(cancellationToken);
        return new ImageFile(response.Value.Content.ToArray(), response.Value.Details.ContentType);
    }

}