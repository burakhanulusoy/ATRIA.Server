namespace ATRIA.Application.Contracts.Infrastructure;

// Bütün API'lerin ortak kullandığı KISA ÖMÜRLÜ küçük bilgiler: sayaç, "bu bir kez yapıldı" işareti, birkaç dakikalık not.
// Her kaydın süresi vardır, dolunca kendiliğinden silinir. Kaybolursa sorun çıkarmayan bilgiler içindir; kalıcı bilgi veritabanındadır.
//   RedisSharedStore:    Redis açıkken. Redis'e ulaşılamazsa bu API'nin belleğiyle devam eder, hata vermez.
//   InMemorySharedStore: Redis kapalıyken.
// Anahtara ve değere isim, mesaj, telefon ya da açık IP adresi yazılmaz (IP için AddressKey).
// Kararlar: proje notları, "Redis adımı, 6. adım kararları (26 Aralık 2026)".
public interface ISharedStore
{
    Task<string?> GetAsync(string key);

    Task SetAsync(string key, string value, TimeSpan lifetime);

    Task RemoveAsync(string key);

    // "Bunu ilk ben mi yapıyorum?" İlk soran true alır; süre dolana kadar soran herkes, hangi API'de olursa olsun, false alır.
    Task<bool> TryTakeAsync(string key, TimeSpan lifetime);
    // "Bu iş bende." İlk alan sahibi olur ve true alır; sahibi her çağrıda süreyi uzatır, başkası false alır.
    // Sahibi susarsa (API kapandı ya da çöktü) süre dolunca işi başkası alır.
    Task<bool> TryHoldAsync(string key, string owner, TimeSpan lifetime);

    // Sayacı bir artırır. Süre ilk sayımla başlar, dolunca sayaç sıfırlanır.
    Task<SharedCount> CountAsync(string key, TimeSpan window);
}

// Count: bu sayımla birlikte kaç oldu. ResetsIn: sayacın sıfırlanmasına kalan süre.
public record SharedCount(long Count, TimeSpan ResetsIn);