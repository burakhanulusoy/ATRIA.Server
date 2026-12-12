using Amazon.S3;
using Amazon.S3.Model;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Infrastructure.Options;
using Microsoft.Extensions.Options;
using System.Net;

namespace ATRIA.Infrastructure.Services.Storage;

public class S3ChatAttachmentStorage(IAmazonS3 s3Client, IOptions<AwsS3Options> s3Options) : IChatAttachmentStorage
{
    public async Task<string> CreateUploadUrlAsync(string key, string contentType, TimeSpan validFor)
    {
        var request = new GetPreSignedUrlRequest
        {
            BucketName = s3Options.Value.BucketName,
            Key = key,
            Verb = HttpVerb.PUT,
            ContentType = contentType,              // İmzaya dahil: farklı türle yükleme reddedilir
            Expires = DateTime.UtcNow.Add(validFor)
        };

        return await s3Client.GetPreSignedURLAsync(request);
    }

    public async Task<StoredObjectInfo?> GetInfoAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            // HEAD isteği: dosyanın içeriği değil, sadece bilgileri gelir
            GetObjectMetadataResponse metadata = await s3Client.GetObjectMetadataAsync(s3Options.Value.BucketName, key, cancellationToken);
            return new StoredObjectInfo(metadata.ContentLength);
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            return null;   // Yüklenmemiş ya da yaşam döngüsü kuralı silmiş
        }
    }

    public async Task<byte[]> ReadHeaderAsync(string key, int byteCount, CancellationToken cancellationToken = default)
    {
        // Range isteği: sadece 0..byteCount-1 arası baytlar indirilir (100 MB'lık dosyanın 16 baytı)
        var request = new GetObjectRequest
        {
            BucketName = s3Options.Value.BucketName,
            Key = key,
            ByteRange = new ByteRange(0, byteCount - 1)
        };

        using GetObjectResponse response = await s3Client.GetObjectAsync(request, cancellationToken);
        using var memory = new MemoryStream();
        await response.ResponseStream.CopyToAsync(memory, cancellationToken);
        return memory.ToArray();
    }

    public async Task MoveAsync(string sourceKey, string destinationKey, CancellationToken cancellationToken = default)
    {
        string bucket = s3Options.Value.BucketName;

        // S3 içinde kopyalama: veri bizim sunucumuzdan geçmez
        await s3Client.CopyObjectAsync(new CopyObjectRequest
        {
            SourceBucket = bucket,
            SourceKey = sourceKey,
            DestinationBucket = bucket,
            DestinationKey = destinationKey,
            ServerSideEncryptionMethod = ServerSideEncryptionMethod.AES256
        }, cancellationToken);

        await s3Client.DeleteObjectAsync(bucket, sourceKey, cancellationToken);
    }

    public async Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        await s3Client.DeleteObjectAsync(s3Options.Value.BucketName, key, cancellationToken);
    }

    public async Task<string> GetDownloadUrlAsync(string key, string fileName, TimeSpan validFor)
    {
        var request = new GetPreSignedUrlRequest
        {
            BucketName = s3Options.Value.BucketName,
            Key = key,
            Verb = HttpVerb.GET,
            Expires = DateTime.UtcNow.Add(validFor)
        };

        // Tarayıcıda gösterilsin (fotoğraf, PDF); gerçek dosya adıyla
        request.ResponseHeaderOverrides.ContentDisposition = $"inline; filename*=UTF-8''{Uri.EscapeDataString(fileName)}";

        return await s3Client.GetPreSignedURLAsync(request);
    }
}