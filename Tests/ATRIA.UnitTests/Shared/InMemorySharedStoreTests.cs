using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Infrastructure.Services.Shared;
using Microsoft.Extensions.Caching.Memory;

namespace ATRIA.UnitTests.Shared;

// Redis kapalıyken kullanılan pano. İstek sınırı, tek kullanımlık bilet ve nöbetçi buna dayanır.
public class InMemorySharedStoreTests
{
    private static readonly TimeSpan Long = TimeSpan.FromMinutes(5);

    private readonly InMemorySharedStore store = new(new MemoryCache(new MemoryCacheOptions()));

    [Fact]
    public async Task Take_SucceedsOnlyOnce()
    {
        Assert.True(await store.TryTakeAsync("bilet", Long));
        Assert.False(await store.TryTakeAsync("bilet", Long));
    }

    [Fact]
    public async Task Take_WhenHundredCallersCompete_OnlyOneWins()
    {
        // Yarış durumu (race condition): kilit olmasaydı bazen iki kişi birden "ben aldım" derdi
        bool[] results = await Task.WhenAll(
            Enumerable.Range(0, 100).Select(_ => Task.Run(() => store.TryTakeAsync("bilet", Long))));

        Assert.Single(results, won => won);
    }

    [Fact]
    public async Task Take_SucceedsAgainAfterLifetime()
    {
        await store.TryTakeAsync("bilet", TimeSpan.FromMilliseconds(50));
        await Task.Delay(300, TestContext.Current.CancellationToken);

        Assert.True(await store.TryTakeAsync("bilet", Long));
    }

    [Fact]
    public async Task Count_IncreasesWithinWindow()
    {
        await store.CountAsync("giris", Long);
        await store.CountAsync("giris", Long);
        SharedCount third = await store.CountAsync("giris", Long);

        Assert.Equal(3, third.Count);
        Assert.True(third.ResetsIn > TimeSpan.Zero && third.ResetsIn <= Long);
    }

    [Fact]
    public async Task Hold_BelongsToFirstOwnerUntilReleased()
    {
        Assert.True(await store.TryHoldAsync("nobet", "api-1", Long));
        Assert.False(await store.TryHoldAsync("nobet", "api-2", Long));
        Assert.True(await store.TryHoldAsync("nobet", "api-1", Long));   // Sahibi süresini uzatabilir

        await store.RemoveAsync("nobet");
        Assert.True(await store.TryHoldAsync("nobet", "api-2", Long));
    }
}