using Amazon.S3;
using Amazon.S3.Model;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Infrastructure.Options;
using Microsoft.Extensions.Options;

namespace ATRIA.Infrastructure.Services.Storage;

// IDocumentStorage'ın AWS S3 ile yazılmış hali.
public class S3DocumentStorage(IAmazonS3 s3Client, IOptions<AwsS3Options> s3Options) : IDocumentStorage
{
    // Özlük belgeleri: eskisiyle aynı klasör yapısı (şirket/kullanıcı/...)
    public async Task<string> UploadAsync(Guid companyId, Guid userId, Stream content, string contentType, CancellationToken cancellationToken = default)
    {
        return await UploadToFolderAsync($"{companyId}/{userId}", content, contentType, cancellationToken);
    }

    public async Task<string> UploadToFolderAsync(string folder, Stream content, string contentType, CancellationToken cancellationToken = default)
    {
        // Anahtar: klasör/yeni-id.uzantı. Kullanıcının dosya adı anahtarda YOK:
        // içinde Türkçe karakter, boşluk ya da kişisel bilgi olabilir. Gerçek ad veritabanında saklanır.
        string key = $"{folder}/{Guid.CreateVersion7()}{GetExtension(contentType)}";

        var request = new PutObjectRequest
        {
            BucketName = s3Options.Value.BucketName,
            Key = key,
            InputStream = content,
            ContentType = contentType,
            // Sunucu tarafı şifreleme: dosya S3'ün diskinde AES-256 ile şifreli durur
            ServerSideEncryptionMethod = ServerSideEncryptionMethod.AES256,
            // Akışı (stream) S3 kapatmasın; açan endpoint kapatır ("await using")
            AutoCloseStream = false
        };

        await s3Client.PutObjectAsync(request, cancellationToken);
        return key;
    }

    public async Task<string> GetDownloadUrlAsync(string storageKey, string fileName, CancellationToken cancellationToken = default)
    {
        var request = new GetPreSignedUrlRequest
        {
            BucketName = s3Options.Value.BucketName,
            Key = storageKey,
            Verb = HttpVerb.GET,
            Expires = DateTime.UtcNow.Add(FileLimits.DocumentLinkLifetime)   // 5 dakika
        };

        // inline: tarayıcı indirmek yerine göstermeye çalışır (PDF görüntüleyici açılır).
        // filename*=UTF-8''...: Türkçe karakterli dosya adının doğru görünmesi için standart yazım.
        request.ResponseHeaderOverrides.ContentDisposition = $"inline; filename*=UTF-8''{Uri.EscapeDataString(fileName)}";

        // İmza bellekte hesaplanır; S3'e istek atılmaz
        return await s3Client.GetPreSignedURLAsync(request);
    }

    public async Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        await s3Client.DeleteObjectAsync(s3Options.Value.BucketName, storageKey, cancellationToken);
    }

    // Uzantı içerik türünden belirlenir; kullanıcının verdiği dosya adına güvenmiyoruz
    private static string GetExtension(string contentType)
    {
        if (contentType == "application/pdf")
        {
            return ".pdf";
        }

        if (contentType == "image/jpeg")
        {
            return ".jpg";
        }

        if (contentType == "image/png")
        {
            return ".png";
        }

        throw new ArgumentException($"Desteklenmeyen belge türü: {contentType}", nameof(contentType));
    }
}