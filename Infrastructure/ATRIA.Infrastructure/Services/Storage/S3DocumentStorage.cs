using Amazon.S3;
using Amazon.S3.Model;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Infrastructure.Options;
using Microsoft.Extensions.Options;

namespace ATRIA.Infrastructure.Services.Storage;

// IDocumentStorage'ın AWS S3 ile yazılmış hali.
// IAmazonS3: AWS'nin S3 istemcisi. ServiceRegistration'da bir kere oluşturup (Singleton) DI ile veriyoruz.
public class S3DocumentStorage(IAmazonS3 s3Client, IOptions<AwsS3Options> options) : IDocumentStorage
{
    public async Task UploadAsync(string key, Stream content, string contentType, CancellationToken cancellationToken = default)
    {
        var request = new PutObjectRequest
        {
            BucketName = options.Value.BucketName,
            Key = key,
            InputStream = content,
            ContentType = contentType,

            // Diskte şifreli sakla (AES-256). Bucket'ın varsayılan şifrelemesi zaten açık;
            // burada da açıkça istiyoruz ki ayar bir gün değişse bile belgeler şifresiz kalmasın.
            ServerSideEncryptionMethod = ServerSideEncryptionMethod.AES256
        };

        await s3Client.PutObjectAsync(request, cancellationToken);
    }

    public async Task<string> GetDownloadUrlAsync(string key, string fileName, TimeSpan validFor)
    {
        var request = new GetPreSignedUrlRequest
        {
            BucketName = options.Value.BucketName,
            Key = key,
            Verb = HttpVerb.GET,                       // Sadece OKUMA linki (bu linkle yükleme ya da silme yapılamaz)
            Expires = DateTime.UtcNow.Add(validFor)    // Bu andan sonra link çalışmaz
        };

        // Tarayıcı dosyayı hangi adla göstersin? "inline": mümkünse tarayıcıda aç (PDF gibi), değilse indir.
        // filename*=UTF-8'': Türkçe karakterli dosya adları ("özgeçmiş.pdf") bozulmasın diye standart yazım.
        request.ResponseHeaderOverrides.ContentDisposition = $"inline; filename*=UTF-8''{Uri.EscapeDataString(fileName)}";

        // Bu işlem AWS'ye istek ATMAZ: link, anahtarımızla bilgisayarımızda imzalanarak üretilir (çok hızlı).
        return await s3Client.GetPreSignedURLAsync(request);
    }

    public async Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        await s3Client.DeleteObjectAsync(options.Value.BucketName, key, cancellationToken);
    }
}