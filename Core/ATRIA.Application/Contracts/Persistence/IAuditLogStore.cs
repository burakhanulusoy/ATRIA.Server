using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Entities;
using System.Net;

namespace ATRIA.Application.Contracts.Persistence;

// İşlem kaydı tablosu. Generic repository kullanılmıyor: o BaseEntity ister ve Update/Delete verir;
// işlem kaydı ise sadece eklenir ve okunur.
public interface IAuditLogStore
{
    // Kaydı EF'e ekler; veritabanına çağıranın SaveChangesAsync'iyle birlikte gider (aynı işlem).
    void Add(AuditLog log);

    // (YENİ) Saklama süresi dolanları GERÇEKTEN siler (gece işi). Silinen kayıt sayısını döner.
    // Bir şirketin kayıtları:
    Task<int> DeleteExpiredAsync(Guid companyId, DateTime beforeUtc, CancellationToken cancellationToken = default);

    // Şirketsiz kayıtlar (yanlış şirket koduyla giriş denemesi):
    Task<int> DeleteExpiredUnownedAsync(DateTime beforeUtc, CancellationToken cancellationToken = default);

    // Bütün şirketlerde (filtreler kapalı) belli bir andan beri bu olay yazıldı mı? Hedef ya da IP verilirse onlara göre daraltılır.
    // Tekrar önleme için: "bu hesaba son bir saatte kilit e-postası gitti mi", "bu IP için son 5 dakikada uyarı yazıldı mı".
    Task<bool> ExistsSinceAsync(string eventCode, DateTime sinceUtc, Guid? targetId, IPAddress? ipAddress, CancellationToken cancellationToken = default);
    // Bu kişi bu hedef için belli bir andan beri bu olayı yazdırdı mı? (kişi raporunu 15 dakikada bir kez kaydetmek için)
    Task<bool> ExistsSinceByActorAsync(string eventCode, DateTime sinceUtc, Guid actorUserId, Guid targetId, CancellationToken cancellationToken = default);

    // Bu hedef için bu olayın EN SON kaydı (kendi şirketinde; şirket filtresi açık). İK'nın kişi sayfasındaki
    // "Güvenliğe alındı" bandı için (P8). Yoksa null.
    Task<AuditLog?> GetLatestAsync(string eventCode, Guid targetId, CancellationToken cancellationToken = default);


    // Bu hedef için, belli bir andan beri BAŞKASININ (işlemi yapan kişi hedef değil) yazdırdığı bu olaylardan en sonuncusu.
    // Profilim'deki "İK bilgini değiştirdi" bandı için (P9). Kendi şirketinde. Yoksa null.
    Task<AuditLog?> GetLatestByOthersAsync(IReadOnlyCollection<string> eventCodes, Guid targetId, DateTime sinceUtc, CancellationToken cancellationToken = default);

    // Bir IP'nin belli bir andan beri yazılmış olayları (bütün şirketlerde): kaç kayıt, kaç farklı hesap.
    Task<AuditIpActivity> GetIpActivityAsync(string eventCode, IPAddress ipAddress, DateTime sinceUtc, CancellationToken cancellationToken = default);
}