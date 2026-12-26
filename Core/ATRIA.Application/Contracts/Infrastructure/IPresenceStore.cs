namespace ATRIA.Application.Contracts.Infrastructure;

// Kim şu an bağlı, kim uzakta? Canlı ve geçici bilgi (veritabanında değil). İki uygulanışı var:
//   InMemoryPresenceStore: Redis kapalıyken. Bilgi API'nin kendi belleğinde; tek API'de doğru çalışır.
//   RedisPresenceStore:    Redis açıkken. Bilgi bütün API'lerin ortak defterinde.
// Kodun geri kalanı hangisinin çalıştığını bilmez.
// Kararlar: proje notları, "Redis adımı, 6. adım kararları (26 Aralık 2026)".
//
// - Bütün metotlar async: Redis ağ üzerinden çalışır.
// - Her metot TEK seferde tamamlanan bir işlem: arada başka bir istek araya giremez.
public interface IPresenceStore
{
    // Bağlantıyı ekler. Kişinin İLK bağlantısıysa true (çevrimiçi oldu). Bağlanmak bir "hareket" sayılır.
    Task<bool> AddConnectionAsync(Guid companyId, Guid userId, string connectionId);

    // Bağlantıyı siler. Kişinin SON bağlantısıysa true (çevrimdışı oldu).
    Task<bool> RemoveConnectionAsync(Guid companyId, Guid userId, string connectionId);

    // Son hareket zamanını şimdi yapar. Kişi Uzakta'ysa true (geri döndü, yayın yapılmalı).
    Task<bool> RecordActivityAsync(Guid companyId, Guid userId);

    // Şirkette bağlı olanlar: kişi Id -> uzakta mı
    Task<IReadOnlyDictionary<Guid, bool>> GetOnlineUsersAsync(Guid companyId);

    // Tek kişinin canlı durumu
    Task<UserPresence> GetUserPresenceAsync(Guid companyId, Guid userId);

    // Bu API'ye bağlı kişileri ortak defterde tazeler ("hâlâ buradalar"). Tazelenmeyen kayıt 90 saniyede geçersiz olur.
    Task RefreshAsync();

    // Kontrol turu: şirketinin süresi kadar hareket etmeyenleri Uzakta yapar, API'si çökmüş kişileri siler.
    // SADECE yeni değişenleri döndürür. idleForByCompany: şirket Id -> süre; listede olmayan şirket için defaultIdleFor.
    Task<PresenceSweep> SweepAsync(IReadOnlyDictionary<Guid, TimeSpan> idleForByCompany, TimeSpan defaultIdleFor);

    // Bu API kapanırken: kendi bağlantılarının hepsini siler. Başka bir API'de de bağlı OLMAYANLARI döndürür (çevrimdışı oldular).
    Task<IReadOnlyList<OnlineUser>> RemoveAllConnectionsAsync();

    // Bu şirketlerde şu an çevrimiçi olanlar. null: ortak deftere ulaşılamıyor, bilinmiyor
    // (GetOnlineUsersAsync'ten farkı: o, ulaşamayınca sadece bu API'nin bildiğiyle cevap verir).
    Task<IReadOnlySet<Guid>?> TryGetOnlineUserIdsAsync(IReadOnlyCollection<Guid> companyIds);
}

public record UserPresence(bool IsOnline, bool IsAway);

// Bağlı kişi ve şirketi
public record OnlineUser(Guid UserId, Guid CompanyId);

// Durumu kontrol turunda değişen kişi. Since (UTC): Uzakta için son hareketinin, düşen için son görüldüğü an.
public record LapsedUser(Guid UserId, Guid CompanyId, DateTime Since);

// Bir kontrol turunun sonucu: yeni uzaklaşanlar ve API'si çöktüğü için düşenler
public record PresenceSweep(IReadOnlyList<LapsedUser> Idle, IReadOnlyList<LapsedUser> Dropped);