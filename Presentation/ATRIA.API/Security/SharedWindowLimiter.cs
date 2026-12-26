using ATRIA.Application.Contracts.Infrastructure;
using System.Diagnostics;
using System.Threading.RateLimiting;

namespace ATRIA.API.Security;

// .NET'in istek sınırlayıcısına takılan, sayacı ORTAK bellekte (ISharedStore) tutan sınırlayıcı: "dakikada 10" bütün API'lerin
// toplamıdır. .NET'in kendi sayacı API başına sayardı; iki API'de sınır iki katına çıkardı.
// Kendisi hiçbir şey saklamaz: 10 saniye kullanılmayınca .NET onu atar, sayaç ortak bellekte kalır.
public sealed class SharedWindowLimiter(ISharedStore store, string key, int permitLimit, TimeSpan window) : RateLimiter
{
    private long lastUsedAt = Stopwatch.GetTimestamp();

    public override TimeSpan? IdleDuration
    {
        get { return Stopwatch.GetElapsedTime(Volatile.Read(ref lastUsedAt)); }
    }

    public override RateLimiterStatistics? GetStatistics()
    {
        return null;
    }

    // .NET önce beklemeden sorar. Ortak sayaca beklemeden bakılamaz: burada sayılmaz, .NET hemen ardından AcquireAsyncCore'u çağırır.
    protected override RateLimitLease AttemptAcquireCore(int permitCount)
    {
        return new Lease(false, null);
    }

    protected override async ValueTask<RateLimitLease> AcquireAsyncCore(int permitCount, CancellationToken cancellationToken)
    {
        Volatile.Write(ref lastUsedAt, Stopwatch.GetTimestamp());

        SharedCount current = await store.CountAsync($"rate-limit:{key}", window);
        return new Lease(current.Count <= permitLimit, current.ResetsIn);
    }

    // Tek isteğin sonucu: geçti mi, geçmediyse ne kadar beklemeli (Retry-After)
    private sealed class Lease(bool isAcquired, TimeSpan? retryAfter) : RateLimitLease
    {
        public override bool IsAcquired
        {
            get { return isAcquired; }
        }

        public override IEnumerable<string> MetadataNames
        {
            get { return retryAfter is null ? [] : [MetadataName.RetryAfter.Name]; }
        }

        public override bool TryGetMetadata(string metadataName, out object? metadata)
        {
            metadata = metadataName == MetadataName.RetryAfter.Name ? retryAfter : null;
            return metadata is not null;
        }
    }
}