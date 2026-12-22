using ATRIA.Infrastructure.Options;
using Azure.Storage.Blobs;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace ATRIA.Infrastructure.Services.SystemHealth.Checks;

// Azure Blob: profil fotoğraflarının deposu (container) duruyor mu? Dosyalara dokunulmaz.
public class AzureBlobHealthCheck(BlobServiceClient blobServiceClient, IOptions<AzureBlobStorageOptions> storageOptions) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        string containerName = storageOptions.Value.ProfilePhotosContainer;
        bool exists = await blobServiceClient.GetBlobContainerClient(containerName).ExistsAsync(cancellationToken);

        return exists
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy($"'{containerName}' deposu bulunamadı.");
    }
}