namespace ATRIA.Infrastructure.Options;

// Secrets.json'daki "Redis" bölümü. Redis: birden çok API'nin ortak belleği (Docker: deploy/redis).
//   "Redis": { "Endpoint": "127.0.0.1:6379", "Password": "..." }
// Endpoint boşsa Redis kapalıdır: API tek başına, kendi belleğiyle çalışır.
// Kararlar: proje notları, "Redis açık kapalı kararları" ve "Redis adımı, 5. adım kararları (26 Aralık 2026)".
public class RedisConnectionOptions
{
    public const string SectionName = "Redis";

    public string Endpoint { get; set; } = string.Empty;   // Adres ve port
    public string Password { get; set; } = string.Empty;   // deploy/redis/.env'deki REDIS_PASSWORD ile aynı

    public bool IsEnabled
    {
        get { return !string.IsNullOrWhiteSpace(Endpoint); }
    }
}