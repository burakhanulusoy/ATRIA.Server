using Amazon.S3;
using Amazon.S3.Model;
using ATRIA.Infrastructure.Options;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace ATRIA.Infrastructure.Services.SystemHealth.Checks;

// Amazon S3: OLMAYAN bir dosyayı ister. Beklenen cevap "böyle bir dosya yok"; gerçek dosyalara dokunulmaz.
// Anahtarın listeleme izni yoksa S3 aynı soruya "AccessDenied" der (dosyanın olup olmadığını söylemez). İki cevap da
// S3'ün ayakta, anahtarın geçerli olduğunu gösterir. Yanlış anahtar ve olmayan depo BAŞKA hata kodu döner, Down sayılır.
public class S3HealthCheck(IAmazonS3 s3Client, IOptions<AwsS3Options> s3Options) : IHealthCheck
{
    private const string MissingKey = "health-check/olmayan-dosya";

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var request = new GetObjectRequest { BucketName = s3Options.Value.BucketName, Key = MissingKey };

        try
        {
            using GetObjectResponse response = await s3Client.GetObjectAsync(request, cancellationToken);
            return HealthCheckResult.Healthy();
        }
        catch (AmazonS3Exception exception) when (exception.ErrorCode is "NoSuchKey" or "AccessDenied")
        {
            return HealthCheckResult.Healthy();
        }
    }
}