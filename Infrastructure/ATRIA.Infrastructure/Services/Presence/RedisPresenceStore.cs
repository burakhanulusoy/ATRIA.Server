using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Infrastructure.Services.Redis;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace ATRIA.Infrastructure.Services.Presence;

// IPresenceStore'un ORTAK DEFTER sürümü (Redis). Singleton.
// Her API iki yere yazar: önce kendi belleğine (bana kimler bağlı?), sonra Redis'e (herkes görsün).
//
// - Kayıtlar 90 saniye geçerli, her API kendi kişilerini 30 saniyede bir tazeler. API çökerse kişileri kendiliğinden düşer.
// - Redis'e ulaşılamazsa hata verilmez, API kendi belleğindekiyle cevap verir. Redis gelince ilk tazelemede defter yeniden dolar.
public class RedisPresenceStore(
    RedisConnection redis,
    InMemoryPresenceStore local,
    ILogger<RedisPresenceStore> logger) : IPresenceStore
{
    private static readonly RedisKey CompaniesKey = "atria:presence:companies";

    private static readonly long EntryLifetime = (long)TimeSpan.FromSeconds(90).TotalMilliseconds;
    private static readonly long LedgerLifetime = (long)TimeSpan.FromHours(1).TotalMilliseconds;   // Bütün API'ler kapanırsa defter de silinsin

    // Bu API'nin defterdeki adı. Her açılışta yenisi: çöken API'nin eski kayıtları yenisine ait sanılmasın.
    private readonly string serverId = Guid.NewGuid().ToString("N");

    public async Task<bool> AddConnectionAsync(Guid companyId, Guid userId, string connectionId)
    {
        bool isFirstHere = await local.AddConnectionAsync(companyId, userId, connectionId);

        RedisResult? isFirst = await RunAsync(PresenceScripts.Connect, companyId,
            Text(userId), serverId, Text(companyId), Now(), EntryLifetime, LedgerLifetime);

        return isFirst is null ? isFirstHere : (bool)isFirst;
    }

    public async Task<bool> RemoveConnectionAsync(Guid companyId, Guid userId, string connectionId)
    {
        bool isLastHere = await local.RemoveConnectionAsync(companyId, userId, connectionId);
        if (!isLastHere)
        {
            return false;   // Bu API'de başka sekmesi açık
        }

        return await LeaveAsync(companyId, userId);
    }

    public async Task<bool> RecordActivityAsync(Guid companyId, Guid userId)
    {
        bool wasAwayHere = await local.RecordActivityAsync(companyId, userId);

        RedisResult? wasAway = await RunAsync(PresenceScripts.RecordActivity, companyId, Text(userId), Now());
        return wasAway is null ? wasAwayHere : (bool)wasAway;
    }

    public async Task<IReadOnlyDictionary<Guid, bool>> GetOnlineUsersAsync(Guid companyId)
    {
        return await TryGetOnlineAsync(companyId) ?? await local.GetOnlineUsersAsync(companyId);
    }

    public async Task<UserPresence> GetUserPresenceAsync(Guid companyId, Guid userId)
    {
        IReadOnlyDictionary<Guid, bool> online = await GetOnlineUsersAsync(companyId);
        bool isOnline = online.TryGetValue(userId, out bool isAway);

        return new UserPresence(isOnline, isAway);
    }

    public async Task RefreshAsync()
    {
        foreach (IGrouping<Guid, LocalPresence> company in local.GetSnapshot().GroupBy(p => p.CompanyId))
        {
            List<RedisValue> arguments = [serverId, Text(company.Key), EntryLifetime, LedgerLifetime];
            foreach (LocalPresence person in company)
            {
                arguments.AddRange([Text(person.UserId), ToMilliseconds(person.LastActivityAt), person.IsAway ? 1 : 0]);
            }

            await RunAsync(PresenceScripts.Refresh, company.Key, [.. arguments]);
        }
    }

    // İki API de bu turu yapar; betik tek parça çalıştığı için her değişikliği sadece biri alır (PresenceScripts.Sweep)
    public async Task<PresenceSweep> SweepAsync(IReadOnlyDictionary<Guid, TimeSpan> idleForByCompany, TimeSpan defaultIdleFor)
    {
        IReadOnlyList<Guid>? companyIds = await TryGetCompaniesAsync();
        if (companyIds is null)
        {
            return await local.SweepAsync(idleForByCompany, defaultIdleFor);
        }

        var idle = new List<LapsedUser>();
        var dropped = new List<LapsedUser>();

        foreach (Guid companyId in companyIds)
        {
            TimeSpan idleFor = idleForByCompany.GetValueOrDefault(companyId, defaultIdleFor);
            long idleBefore = Now() - (long)idleFor.TotalMilliseconds;

            RedisResult? result = await RunAsync(PresenceScripts.Sweep, companyId, Text(companyId), idleBefore, EntryLifetime);
            RedisValue[] changes = (RedisValue[]?)result ?? [];

            for (int i = 0; i + 2 < changes.Length; i += 3)
            {
                var person = new LapsedUser(Guid.Parse(changes[i].ToString()), companyId, FromMilliseconds((long)changes[i + 2]));
                (changes[i + 1] == "idle" ? idle : dropped).Add(person);
            }
        }

        local.MarkAway(idle.Select(person => person.UserId));
        return new PresenceSweep(idle, dropped);
    }

    public async Task<IReadOnlyList<OnlineUser>> RemoveAllConnectionsAsync()
    {
        var wentOffline = new List<OnlineUser>();
        foreach (OnlineUser person in await local.RemoveAllConnectionsAsync())
        {
            if (await LeaveAsync(person.CompanyId, person.UserId))
            {
                wentOffline.Add(person);
            }
        }

        return wentOffline;
    }

    public async Task<IReadOnlySet<Guid>?> TryGetOnlineUserIdsAsync(IReadOnlyCollection<Guid> companyIds)
    {
        var userIds = new HashSet<Guid>();
        foreach (Guid companyId in companyIds)
        {
            IReadOnlyDictionary<Guid, bool>? online = await TryGetOnlineAsync(companyId);
            if (online is null)
            {
                return null;
            }

            userIds.UnionWith(online.Keys);
        }

        return userIds;
    }

    // Kişi bu API'den ayrıldı. true: hiçbir API'de kalmadı.
    private async Task<bool> LeaveAsync(Guid companyId, Guid userId)
    {
        RedisResult? isLast = await RunAsync(PresenceScripts.Disconnect, companyId, Text(userId), serverId);
        return isLast is null || (bool)isLast;
    }

    private async Task<IReadOnlyDictionary<Guid, bool>?> TryGetOnlineAsync(Guid companyId)
    {
        RedisResult? result = await RunAsync(PresenceScripts.GetOnline, companyId);
        if (result is null)
        {
            return null;
        }

        RedisValue[] pairs = (RedisValue[]?)result ?? [];
        var online = new Dictionary<Guid, bool>(pairs.Length / 2);
        for (int i = 0; i + 1 < pairs.Length; i += 2)
        {
            online[Guid.Parse(pairs[i].ToString())] = (bool)pairs[i + 1];
        }

        return online;
    }

    private async Task<IReadOnlyList<Guid>?> TryGetCompaniesAsync()
    {
        RedisValue[]? companyIds = await TryAsync(database => database.SetMembersAsync(CompaniesKey));
        return companyIds?.Select(id => Guid.Parse(id.ToString())).ToList();
    }

    // Betiği şirketin defterinde çalıştırır. null: Redis'e ulaşılamadı.
    private async Task<RedisResult?> RunAsync(string script, Guid companyId, params RedisValue[] arguments)
    {
        RedisKey[] keys = [$"atria:presence:{Text(companyId)}", CompaniesKey];
        return await TryAsync(database => database.ScriptEvaluateAsync(script, keys, arguments));
    }

    private async Task<T?> TryAsync<T>(Func<IDatabase, Task<T>> action) where T : class
    {
        try
        {
            IConnectionMultiplexer connection = await redis.GetAsync();
            return await action(connection.GetDatabase());
        }
        catch (RedisServerException exception)
        {
            // Redis açık ama işlemi reddetti (ör. bellek dolu): beklenmez, görünür olsun
            logger.LogError(exception, "Çevrimiçi bilgisi Redis'e yazılamadı.");
            return null;
        }
        catch (Exception exception) when (exception is RedisException or TimeoutException)
        {
            // Kesintiyi RedisConnection ve Sistem durumu zaten bildirir; burada her işlem için uyarı yazılmaz
            logger.LogDebug(exception, "Redis'e ulaşılamadı, API kendi belleğiyle devam ediyor.");
            return null;
        }
    }

    private static string Text(Guid id)
    {
        return id.ToString("N");
    }

    private static long Now()
    {
        return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    }

    private static long ToMilliseconds(DateTime utc)
    {
        return new DateTimeOffset(utc, TimeSpan.Zero).ToUnixTimeMilliseconds();
    }

    private static DateTime FromMilliseconds(long milliseconds)
    {
        return DateTimeOffset.FromUnixTimeMilliseconds(milliseconds).UtcDateTime;
    }
}