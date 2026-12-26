using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.StackExchangeRedis;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace ATRIA.API.Hubs;

// Canlı sinyalleri Redis üzerinden bütün API'lere dağıtan hazır SignalR sınıfı (RedisHubLifetimeManager), tek farkla:
// Redis kapalıyken gönderim HATA VERMEZ. Sinyal "ekranını yenile" haberidir, asıl kayıt veritabanındadır. Hata verseydi
// kaydedilmiş bir mesaj kullanıcıya "gönderilemedi" görünür, kişi onu ikinci kez gönderirdi.
//
// Bağlanırken hata yutulmaz: Redis yokken kurulan bağlantı hiç sinyal alamazdı. Bağlantı kapanır, tarayıcı yeniden dener.
// Kararlar: proje notları, "Redis adımı, 5. adım kararları (26 Aralık 2026)".
public class SafeRedisHubLifetimeManager<THub>(
    ILogger<SafeRedisHubLifetimeManager<THub>> logger,
    ILogger<RedisHubLifetimeManager<THub>> redisLogger,
    IOptions<RedisOptions> redisOptions,
    IHubProtocolResolver protocolResolver,
    IOptions<HubOptions> globalHubOptions,
    IOptions<HubOptions<THub>> hubOptions)
    : RedisHubLifetimeManager<THub>(redisLogger, redisOptions, protocolResolver, globalHubOptions, hubOptions)
    where THub : Hub
{
    private static readonly TimeSpan LogInterval = TimeSpan.FromMinutes(1);   // Kesintide log dolmasın
    private DateTime nextLogAt = DateTime.MinValue;

    public override Task SendAllAsync(string methodName, object?[] args, CancellationToken cancellationToken = default)
    {
        return TryAsync(methodName, () => base.SendAllAsync(methodName, args, cancellationToken));
    }

    public override Task SendAllExceptAsync(string methodName, object?[] args, IReadOnlyList<string> excludedConnectionIds, CancellationToken cancellationToken = default)
    {
        return TryAsync(methodName, () => base.SendAllExceptAsync(methodName, args, excludedConnectionIds, cancellationToken));
    }

    public override Task SendConnectionAsync(string connectionId, string methodName, object?[] args, CancellationToken cancellationToken = default)
    {
        return TryAsync(methodName, () => base.SendConnectionAsync(connectionId, methodName, args, cancellationToken));
    }

    public override Task SendConnectionsAsync(IReadOnlyList<string> connectionIds, string methodName, object?[] args, CancellationToken cancellationToken = default)
    {
        return TryAsync(methodName, () => base.SendConnectionsAsync(connectionIds, methodName, args, cancellationToken));
    }

    public override Task SendGroupAsync(string groupName, string methodName, object?[] args, CancellationToken cancellationToken = default)
    {
        return TryAsync(methodName, () => base.SendGroupAsync(groupName, methodName, args, cancellationToken));
    }

    public override Task SendGroupExceptAsync(string groupName, string methodName, object?[] args, IReadOnlyList<string> excludedConnectionIds, CancellationToken cancellationToken = default)
    {
        return TryAsync(methodName, () => base.SendGroupExceptAsync(groupName, methodName, args, excludedConnectionIds, cancellationToken));
    }

    public override Task SendGroupsAsync(IReadOnlyList<string> groupNames, string methodName, object?[] args, CancellationToken cancellationToken = default)
    {
        return TryAsync(methodName, () => base.SendGroupsAsync(groupNames, methodName, args, cancellationToken));
    }

    public override Task SendUserAsync(string userId, string methodName, object?[] args, CancellationToken cancellationToken = default)
    {
        return TryAsync(methodName, () => base.SendUserAsync(userId, methodName, args, cancellationToken));
    }

    public override Task SendUsersAsync(IReadOnlyList<string> userIds, string methodName, object?[] args, CancellationToken cancellationToken = default)
    {
        return TryAsync(methodName, () => base.SendUsersAsync(userIds, methodName, args, cancellationToken));
    }

    public override Task OnDisconnectedAsync(HubConnectionContext connection)
    {
        return TryAsync(nameof(OnDisconnectedAsync), () => base.OnDisconnectedAsync(connection));
    }

    private async Task TryAsync(string signal, Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception exception) when (exception is RedisException or TimeoutException)
        {
            LogFailure(signal, exception);
        }
    }

    private void LogFailure(string signal, Exception exception)
    {
        DateTime now = DateTime.UtcNow;
        if (now < nextLogAt)
        {
            return;
        }

        nextLogAt = now + LogInterval;
        logger.LogWarning(exception, "Canlı sinyal gönderilemedi, Redis'e ulaşılamıyor: {Signal}. Bu uyarı en fazla dakikada bir yazılır.", signal);
    }
}