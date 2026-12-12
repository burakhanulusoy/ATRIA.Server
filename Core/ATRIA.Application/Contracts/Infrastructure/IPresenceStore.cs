namespace ATRIA.Application.Contracts.Infrastructure;

// Kim şu an bağlı, kim uzakta? Canlı ve geçici bilgi (veritabanında değil).
// Şimdilik bellekte (InMemoryPresenceStore), ileride Redis'te. Kodun geri kalanı değişmez.
//
// Redis'e hazır tasarım kuralları:
// - Bütün metotlar async: Redis ağ üzerinden çalışır.
// - Her metot TEK seferde tamamlanan bir işlem: arada başka bir istek araya giremez.
// - İçerideki veri yapısı dışarı açılmaz; sadece bu metotlar kullanılır.
public interface IPresenceStore
{
    // Bağlantıyı ekler. Kişinin İLK bağlantısıysa true (çevrimiçi oldu). Bağlanmak bir "hareket" sayılır.
    Task<bool> AddConnectionAsync(Guid companyId, Guid userId, string connectionId);

    // Bağlantıyı siler. Kişinin SON bağlantısıysa true (çevrimdışı oldu).
    Task<bool> RemoveConnectionAsync(Guid userId, string connectionId);

    // Son hareket zamanını şimdi yapar. Kişi Uzakta'ysa true (geri döndü, yayın yapılmalı).
    Task<bool> RecordActivityAsync(Guid userId);

    // Belirtilen süredir hareket etmeyen ve henüz Uzakta olmayanları Uzakta yapar; YENİ uzaklaşanları döndürür.
    Task<IReadOnlyList<IdleUser>> MarkIdleUsersAsAwayAsync(TimeSpan idleFor);

    // Şirkette bağlı olanlar: kişi Id -> uzakta mı
    Task<IReadOnlyDictionary<Guid, bool>> GetOnlineUsersAsync(Guid companyId);

    // Tek kişinin canlı durumu
    Task<UserPresence> GetUserPresenceAsync(Guid userId);
}

public record UserPresence(bool IsOnline, bool IsAway);

// Uzakta olan kişi + yayın için şirketi
public record IdleUser(Guid UserId, Guid CompanyId);