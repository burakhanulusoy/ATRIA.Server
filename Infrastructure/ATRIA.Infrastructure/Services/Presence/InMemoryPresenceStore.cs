using ATRIA.Application.Contracts.Infrastructure;

namespace ATRIA.Infrastructure.Services.Presence;

// IPresenceStore'un BELLEK sürümü. Tek sunucuda tam doğru çalışır. Singleton.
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

    public Task<bool> RemoveConnectionAsync(Guid userId, string connectionId)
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

    public Task<bool> RecordActivityAsync(Guid userId)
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

    public Task<IReadOnlyList<IdleUser>> MarkIdleUsersAsAwayAsync(IReadOnlyDictionary<Guid, TimeSpan> idleForByCompany, TimeSpan defaultIdleFor)
    {
        lock (gate)
        {
            DateTime now = DateTime.UtcNow;
            var newlyAway = new List<IdleUser>();

            foreach (var (userId, entry) in users)
            {
                // Her kişi kendi şirketinin süresiyle ölçülür
                TimeSpan idleFor = idleForByCompany.GetValueOrDefault(entry.CompanyId, defaultIdleFor);

                // Zaten uzaktaysa tekrar yayın yapılmaz
                if (!entry.IsAway && entry.LastActivityAt < now - idleFor)
                {
                    entry.IsAway = true;
                    newlyAway.Add(new IdleUser(userId, entry.CompanyId, entry.LastActivityAt));
                }
            }

            return Task.FromResult<IReadOnlyList<IdleUser>>(newlyAway);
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

    public Task<UserPresence> GetUserPresenceAsync(Guid userId)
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

    public Task<IReadOnlyList<OnlineUser>> GetAllOnlineUsersAsync()
    {
        lock (gate)
        {
            IReadOnlyList<OnlineUser> online = users
                .Select(pair => new OnlineUser(pair.Key, pair.Value.CompanyId))
                .ToList();

            return Task.FromResult(online);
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