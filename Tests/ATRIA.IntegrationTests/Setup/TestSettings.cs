using System.Security.Cryptography;

namespace ATRIA.IntegrationTests.Setup;

// Secrets.json'un testteki karşılığı. Repoda sır yok: bütün anahtarlar her çalıştırmada yeniden ve rastgele üretilir.
// Dış servislerin anahtarları uydurma; API açılırken sadece dolu olup olmadıklarına bakar.
public static class TestSettings
{
    private const string NotUsed = "test-not-used";

    public static IReadOnlyDictionary<string, string> Create(string postgresConnection, string redisEndpoint)
    {
        return new Dictionary<string, string>
        {
            // Geçici kaplar
            ["ConnectionStrings:PostgreSql"] = postgresConnection,
            ["Redis:Endpoint"] = redisEndpoint,

            // Atria'nın kendi anahtarları
            ["JwtOptions:Issuer"] = "atria-api",
            ["JwtOptions:Audience"] = "atria-client",
            ["JwtOptions:Key"] = RandomKey(64),
            ["JwtOptions:ExpireInMinutes"] = "60",
            ["JwtOptions:RefreshTokenHours"] = "12",
            ["JwtOptions:RememberMeRefreshTokenDays"] = "30",
            ["VerificationCodes:HmacKey"] = RandomKey(32),
            ["MessageEncryption:CurrentKeyId"] = "test",
            ["MessageEncryption:Keys:test"] = RandomKey(32),

            // E-posta gönderilmez
            ["EmailOptions:SendingDisabled"] = "true",
            ["EmailOptions:AppUrl"] = "https://localhost",

            // Dış servisler (sahteleri AtriaApi'de; geri kalanı bu testlerde hiç çağrılmaz)
            ["Sms:TurkeySms:ApiKey"] = NotUsed,
            ["Turnstile:SecretKey"] = NotUsed,
            ["LiveKit:ApiSecret"] = RandomKey(32),
            ["AwsS3:AccessKeyId"] = NotUsed,
            ["AwsS3:SecretAccessKey"] = NotUsed,
            ["AwsS3:Region"] = "eu-central-1",
            ["AwsS3:BucketName"] = NotUsed,
            ["AzureBlobStorage:ConnectionString"] = "UseDevelopmentStorage=true",
            ["AzureBlobStorage:ProfilePhotosContainer"] = "profile-photos",
            ["AzureBlobStorage:CompanyLogosContainer"] = "company-logos",

            // Bir test kalırsa sebebi burada: Tests/ATRIA.IntegrationTests/bin/Debug/net11.0/logs
            ["Logs:FilePath"] = Path.Combine(AppContext.BaseDirectory, "logs", "atria-.log")
        };
    }

    private static string RandomKey(int byteCount)
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(byteCount));
    }
}