namespace ATRIA.Infrastructure.Options;

// Secrets.json'daki "AwsS3" bölümü. Sadece Infrastructure kullandığı için burada.
public class AwsS3Options
{
    public const string SectionName = "AwsS3";

    public string AccessKeyId { get; set; } = string.Empty;
    public string SecretAccessKey { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;       // "eu-central-1"
    public string BucketName { get; set; } = string.Empty;
}