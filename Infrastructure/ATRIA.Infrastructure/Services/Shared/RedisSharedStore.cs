using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Infrastructure.Services.Redis;
using StackExchange.Redis;

namespace ATRIA.Infrastructure.Services.Shared;

// ISharedStore'un ORTAK sürümü (Redis). Singleton.
// Redis'e ulaşılamazsa bu API'nin kendi belleği kullanılır: sayaçlar o süre boyunca API başına sayar, hiçbir istek hata almaz.
public class RedisSharedStore(RedisConnection redis, InMemorySharedStore local) : ISharedStore
{
    private const string KeyPrefix = "atria:";

    // Artır; ilk sayımsa süreyi başlat; sayıyı ve kalan süreyi dön. Betik (Lua) tek parça çalışır:
    // "artırdım ama süre veremeden API kapandı, sayaç hiç silinmedi" durumu olamaz.
    private const string CountScript = """
        local count = redis.call('INCR', KEYS[1])
        if count == 1 then redis.call('PEXPIRE', KEYS[1], ARGV[1]) end
        return { count, redis.call('PTTL', KEYS[1]) }
        """;

    public async Task<string?> GetAsync(string key)
    {
        (bool isReached, RedisValue value) = await redis.TryRunAsync(database => database.StringGetAsync(NameOf(key)));
        return isReached ? (string?)value : await local.GetAsync(key);
    }

    public async Task SetAsync(string key, string value, TimeSpan lifetime)
    {
        (bool isReached, _) = await redis.TryRunAsync(database => database.StringSetAsync(NameOf(key), value, lifetime));
        if (!isReached)
        {
            await local.SetAsync(key, value, lifetime);
        }
    }

    public async Task RemoveAsync(string key)
    {
        await local.RemoveAsync(key);   // Kesintide yazılmış olabilir
        await redis.TryRunAsync(database => database.KeyDeleteAsync(NameOf(key)));
    }

    public async Task<bool> TryTakeAsync(string key, TimeSpan lifetime)
    {
        // When.NotExists: kayıt yoksa yazar ve true döner, varsa dokunmaz ve false döner. Redis bunu tek hamlede yapar.
        (bool isReached, bool isTaken) = await redis.TryRunAsync(
            database => database.StringSetAsync(NameOf(key), "1", lifetime, When.NotExists));

        return isReached ? isTaken : await local.TryTakeAsync(key, lifetime);
    }

    public async Task<SharedCount> CountAsync(string key, TimeSpan window)
    {
        RedisKey[] keys = [NameOf(key)];
        RedisValue[] arguments = [(long)window.TotalMilliseconds];

        (bool isReached, RedisResult? result) = await redis.TryRunAsync(
            database => database.ScriptEvaluateAsync(CountScript, keys, arguments));

        if (!isReached || (RedisValue[]?)result is not [RedisValue count, RedisValue remaining])
        {
            return await local.CountAsync(key, window);
        }

        return new SharedCount((long)count, TimeSpan.FromMilliseconds((long)remaining));
    }

    private static RedisKey NameOf(string key)
    {
        return KeyPrefix + key;
    }
}