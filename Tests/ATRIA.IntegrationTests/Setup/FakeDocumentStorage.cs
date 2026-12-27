using ATRIA.Application.Contracts.Infrastructure;
using System.Collections.Concurrent;

namespace ATRIA.IntegrationTests.Setup;

// AWS S3'ün yerine geçer: dosyanın kendisini saklamaz, sadece hangi klasöre yüklendiğini aklında tutar
public sealed class FakeDocumentStorage : IDocumentStorage
{
    private readonly ConcurrentDictionary<string, bool> storedKeys = new();

    public Task<string> UploadAsync(
        Guid companyId, Guid userId, Stream content, string contentType, CancellationToken cancellationToken = default)
    {
        return UploadToFolderAsync($"{companyId}/{userId}", content, contentType, cancellationToken);
    }

    public Task<string> UploadToFolderAsync(
        string folder, Stream content, string contentType, CancellationToken cancellationToken = default)
    {
        string key = $"{folder}/{Guid.NewGuid():N}";
        storedKeys[key] = true;

        return Task.FromResult(key);
    }

    public Task<string> GetDownloadUrlAsync(string storageKey, string fileName, CancellationToken cancellationToken = default)
    {
        return Task.FromResult($"https://documents.test/{storageKey}");
    }

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        storedKeys.TryRemove(storageKey, out _);
        return Task.CompletedTask;
    }

    // Bu kişinin klasörüne dosya yüklendi mi?
    public bool HasFileOf(Guid userId)
    {
        return storedKeys.Keys.Any(key => key.Contains($"/{userId}/"));
    }
}