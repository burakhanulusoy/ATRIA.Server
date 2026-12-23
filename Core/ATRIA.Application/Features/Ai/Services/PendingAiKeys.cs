using ATRIA.Application.Features.Ai.Models;

namespace ATRIA.Application.Features.Ai.Services;

// Denenmiş ama SMS kodu henüz yazılmamış yeni anahtarlar. Singleton, bellekte ve şifreli: onaylanmayan anahtar
// veritabanına hiç yazılmaz. Uygulama yeniden başlarsa anahtar yeniden eklenir.
public class PendingAiKeys
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    private readonly object gate = new();
    private readonly Dictionary<Guid, PendingAiKey> keysByUser = [];

    // Kişinin önceki bekleyen anahtarının yerine geçer
    public void Set(Guid userId, PendingAiKey key)
    {
        lock (gate)
        {
            keysByUser[userId] = key;
        }
    }

    public PendingAiKey? Get(Guid userId, DateTime now)
    {
        lock (gate)
        {
            if (!keysByUser.TryGetValue(userId, out PendingAiKey? key))
            {
                return null;
            }

            if (key.ExpiresAt <= now)
            {
                keysByUser.Remove(userId);
                return null;
            }

            return key;
        }
    }

    public void Remove(Guid userId)
    {
        lock (gate)
        {
            keysByUser.Remove(userId);
        }
    }
}