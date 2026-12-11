namespace ATRIA.Application.Contracts.Infrastructure;

// Görsellerin depolandığı yer (Azure Blob). İki ayrı container:
//   profile-photos → KAPALI; imzalı link ile gösterilir (kişisel veri)
//   company-logos  → HERKESE AÇIK okuma; giriş ekranında (token olmadan) görünmesi gerekiyor
// "blobName": dosyanın container içindeki yolu, örn. "companies/{şirketId}/users/{kişiId}/photo.jpg"
public interface IImageStorage
{
    // Profil fotoğrafını yükler.
    Task UploadProfilePhotoAsync(string blobName, Stream content, string contentType, CancellationToken cancellationToken = default);

    // Profil fotoğrafı için imzalı link üretir. Veritabanında link DEĞİL blobName tutulur; link her gösterimde üretilir.
    string GetProfilePhotoUrl(string blobName, TimeSpan validFor);

    Task DeleteProfilePhotoAsync(string blobName, CancellationToken cancellationToken = default);

    // Şirket logosunu yükler ve HERKESE AÇIK adresini döner (bu adres değişmez, veritabanına doğrudan yazılabilir).
    Task<string> UploadCompanyLogoAsync(string blobName, Stream content, string contentType, CancellationToken cancellationToken = default);

    Task DeleteCompanyLogoAsync(string blobName, CancellationToken cancellationToken = default);
}