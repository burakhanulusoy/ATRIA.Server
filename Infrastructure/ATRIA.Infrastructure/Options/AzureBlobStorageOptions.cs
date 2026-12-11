namespace ATRIA.Infrastructure.Options;

// Secrets.json'daki "AzureBlobStorage" bölümü.
public class AzureBlobStorageOptions
{
    public const string SectionName = "AzureBlobStorage";

    public string ConnectionString { get; set; } = string.Empty;
    public string ProfilePhotosContainer { get; set; } = string.Empty;   // "profile-photos"
    public string CompanyLogosContainer { get; set; } = string.Empty;    // "company-logos"
}