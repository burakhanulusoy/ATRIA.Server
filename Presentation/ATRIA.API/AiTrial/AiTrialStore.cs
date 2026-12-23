using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;

namespace ATRIA.API.AiTrial;

// Açık deneme toplantısı. Aynı anda TEK deneme olur: yenisi açılınca eskisinin bağlantıları çalışmaz.
// Singleton, bellekte.
public class AiTrialStore
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(3);

    private readonly ConcurrentDictionary<string, AiTrialEntry> entries = new();

    public AiTrialRoom Create(string title, IReadOnlyList<string> names)
    {
        List<AiTrialGuest> guests = names
            .Select((name, index) => new AiTrialGuest(name, isHost: index == 0, RandomNumberGenerator.GetHexString(48, lowercase: true)))
            .ToList();

        var room = new AiTrialRoom(title, guests);

        entries.Clear();
        foreach (AiTrialGuest guest in guests)
        {
            entries[guest.Key] = new AiTrialEntry(room, guest);
        }

        return room;
    }

    // Bağlantıdaki anahtar geçerli mi? Süresi (3 saat) dolduysa geçersiz sayılır.
    public bool TryFind(string? key, [NotNullWhen(true)] out AiTrialEntry? entry)
    {
        entry = null;
        if (string.IsNullOrEmpty(key) || !entries.TryGetValue(key, out AiTrialEntry? found))
        {
            return false;
        }

        if (DateTime.UtcNow - found.Room.CreatedAt > Lifetime)
        {
            entries.TryRemove(key, out _);
            return false;
        }

        entry = found;
        return true;
    }
}

public record AiTrialEntry(AiTrialRoom Room, AiTrialGuest Guest);