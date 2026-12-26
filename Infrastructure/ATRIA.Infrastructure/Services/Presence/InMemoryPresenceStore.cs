using ATRIA.Application.Contracts.Infrastructure;

namespace ATRIA.Infrastructure.Services.Presence;

// IPresenceStore'un BELLEK sürümü. Singleton. İki yerde kullanılır:
//   - Redis kapalıysa tek başına (tek API'de tam doğru çalışır).
//   - Redis açıksa RedisPresenceStore'un içinde: "bana bağlı olanlar" listesi ve Redis'e ulaşılamadığında yedek.
// Kilit (lock): aynı anda birçok bağlantı/hareket gelebilir; her işlem kilit içinde, kısa ve tek parça.
public class InMemoryPresenceStore : IPresenceStore
{
    private readonly Lock gate = new();
    private readonly Dictionary<Guid, UserConnections> users = [];

    public Task<bool> AddConnectionAsync(Guid companyId, Guid userId, string connectionId)
    {
        lock (gate)
        {
            if (!users.TryGetValue(userId, out UserConnections? entry))
            {
                entry = new UserConnections(companyId);
                users[userId] = entry;
            }

            bool isFirstConnection = entry.ConnectionIds.Count == 0;
            entry.ConnectionIds.Add(connectionId);

            // Bağlanmak bir hareket: uzakta değil, son hareket şimdi
            entry.LastActivityAt = DateTime.UtcNow;
            entry.IsAway = false;

            return Task.FromResult(isFirstConnection);
        }
    }

    public Task<bool> RemoveConnectionAsync(Guid companyId, Guid userId, string connectionId)
    {
        lock (gate)
        {
            if (!users.TryGetValue(userId, out UserConnections? entry))
            {
                return Task.FromResult(false);
            }

            entry.ConnectionIds.Remove(connectionId);

            if (entry.ConnectionIds.Count == 0)
            {
                users.Remove(userId);
                return Task.FromResult(true);
            }

            return Task.FromResult(false);
        }
    }

    public Task<bool> RecordActivityAsync(Guid companyId, Guid userId)
    {
        lock (gate)
        {
            if (!users.TryGetValue(userId, out UserConnections? entry))
            {
                return Task.FromResult(false);   // Bağlı değil
            }

            bool wasAway = entry.IsAway;
            entry.LastActivityAt = DateTime.UtcNow;
            entry.IsAway = false;

            return Task.FromResult(wasAway);
        }
    }

    public Task<IReadOnlyDictionary<Guid, bool>> GetOnlineUsersAsync(Guid companyId)
    {
        lock (gate)
        {
            // Kopya döndürülür: dışarıdaki kod içerideki sözlüğe dokunamaz
            IReadOnlyDictionary<Guid, bool> online = users
                .Where(pair => pair.Value.CompanyId == companyId)
                .ToDictionary(pair => pair.Key, pair => pair.Value.IsAway);

            return Task.FromResult(online);
        }
    }

    public Task<UserPresence> GetUserPresenceAsync(Guid companyId, Guid userId)
    {
        lock (gate)
        {
            if (users.TryGetValue(userId, out UserConnections? entry))
            {
                return Task.FromResult(new UserPresence(true, entry.IsAway));
            }

            return Task.FromResult(new UserPresence(false, false));
        }
    }

    // Tek API'de tazelenecek ortak defter yok
    public Task RefreshAsync()
    {
        return Task.CompletedTask;
    }

    // Tek API'de "düşen" olmaz: API çökerse bu bellek de gider, açık oturumları ActivitySessionService kapatır
    public Task<PresenceSweep> SweepAsync(IReadOnlyDictionary<Guid, TimeSpan> idleForByCompany, TimeSpan defaultIdleFor)
    {
        lock (gate)
        {
            DateTime now = DateTime.UtcNow;
            var newlyAway = new List<LapsedUser>();

            foreach (var (userId, entry) in users)
            {
                // Her kişi kendi şirketinin süresiyle ölçülür
                TimeSpan idleFor = idleForByCompany.GetValueOrDefault(entry.CompanyId, defaultIdleFor);

                // Zaten uzaktaysa tekrar yayın yapılmaz
                if (!entry.IsAway && entry.LastActivityAt < now - idleFor)
                {
                    entry.IsAway = true;
                    newlyAway.Add(new LapsedUser(userId, entry.CompanyId, entry.LastActivityAt));
                }
            }

            return Task.FromResult(new PresenceSweep(newlyAway, []));
        }
    }

    public Task<IReadOnlyList<OnlineUser>> RemoveAllConnectionsAsync()
    {
        lock (gate)
        {
            IReadOnlyList<OnlineUser> removed = users
                .Select(pair => new OnlineUser(pair.Key, pair.Value.CompanyId))
                .ToList();

            users.Clear();
            return Task.FromResult(removed);
        }
    }

    public Task<IReadOnlySet<Guid>?> TryGetOnlineUserIdsAsync(IReadOnlyCollection<Guid> companyIds)
    {
        lock (gate)
        {
            IReadOnlySet<Guid> online = users
                .Where(pair => companyIds.Contains(pair.Value.CompanyId))
                .Select(pair => pair.Key)
                .ToHashSet();

            return Task.FromResult<IReadOnlySet<Guid>?>(online);
        }
    }

    // ---------- Sadece RedisPresenceStore kullanır ----------

    // Bu API'ye bağlı herkes (ortak defteri tazelemek için)
    public IReadOnlyList<LocalPresence> GetSnapshot()
    {
        lock (gate)
        {
            return users
                .Select(pair => new LocalPresence(pair.Key, pair.Value.CompanyId, pair.Value.LastActivityAt, pair.Value.IsAway))
                .ToList();
        }
    }

    // Uzakta kararı ortak defterde verildi: buradaki kopya da aynısını bilsin
    public void MarkAway(IEnumerable<Guid> userIds)
    {
        lock (gate)
        {
            foreach (Guid userId in userIds)
            {
                if (users.TryGetValue(userId, out UserConnections? entry))
                {
                    entry.IsAway = true;
                }
            }
        }
    }

    private sealed class UserConnections(Guid companyId)
    {
        public Guid CompanyId { get; } = companyId;
        public HashSet<string> ConnectionIds { get; } = [];
        public DateTime LastActivityAt { get; set; } = DateTime.UtcNow;
        public bool IsAway { get; set; }
    }
}

public record LocalPresence(Guid UserId, Guid CompanyId, DateTime LastActivityAt, bool IsAway);