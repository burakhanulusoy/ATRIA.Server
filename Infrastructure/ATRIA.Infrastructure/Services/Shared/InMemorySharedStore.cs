using ATRIA.Application.Contracts.Infrastructure;
using Microsoft.Extensions.Caching.Memory;

namespace ATRIA.Infrastructure.Services.Shared;

// ISharedStore'un BELLEK sürümü. Singleton. İki yerde kullanılır:
//   - Redis kapalıysa tek başına (tek API'de tam doğru çalışır).
//   - Redis açıksa RedisSharedStore'un içinde: Redis'e ulaşılamadığında yedek.
// Kilit: "var mı bak, yoksa yaz" ve "bir artır" tek parça olsun, aynı anda gelen iki istek de true almasın.
public class InMemorySharedStore(IMemoryCache cache) : ISharedStore
{
    private readonly Lock gate = new();

    public Task<string?> GetAsync(string key)
    {
        return Task.FromResult(cache.Get<string>(key));
    }

    public Task SetAsync(string key, string value, TimeSpan lifetime)
    {
        cache.Set(key, value, lifetime);
        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key)
    {
        cache.Remove(key);
        return Task.CompletedTask;
    }

    public Task<bool> TryTakeAsync(string key, TimeSpan lifetime)
    {
        lock (gate)
        {
            if (cache.TryGetValue(key, out _))
            {
                return Task.FromResult(false);
            }

            cache.Set(key, true, lifetime);
            return Task.FromResult(true);
        }
    }


    public Task<bool> TryHoldAsync(string key, string owner, TimeSpan lifetime)
    {
        lock (gate)
        {
            string? current = cache.Get<string>(key);
            if (current is not null && current != owner)
            {
                return Task.FromResult(false);
            }

            cache.Set(key, owner, lifetime);
            return Task.FromResult(true);
        }
    }


    public Task<SharedCount> CountAsync(string key, TimeSpan window)
    {
        lock (gate)
        {
            DateTime now = DateTime.UtcNow;
            CountWindow? current = cache.Get<CountWindow>(key);

            if (current is null || current.EndsAt <= now)
            {
                current = new CountWindow(now + window);
                cache.Set(key, current, window);
            }

            current.Count++;
            return Task.FromResult(new SharedCount(current.Count, current.EndsAt - now));
        }
    }

    private sealed class CountWindow(DateTime endsAt)
    {
        public DateTime EndsAt { get; } = endsAt;
        public long Count { get; set; }
    }
}