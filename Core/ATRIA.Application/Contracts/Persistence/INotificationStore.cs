using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Contracts.Persistence;

// Zildeki bildirimler. Her metot kişiyi (ya da şirketi) AÇIKÇA alır: bildirimi arka plan işleri de yazar, orada token yoktur.
public interface INotificationStore
{
    // Hemen kaydeder. Birleşen bildirimde satırı aynı anda başka bir istek açtıysa kaydetmez ve false döner.
    Task<bool> AddAsync(Notification notification, CancellationToken cancellationToken = default);

    // Kişinin birleşen bildirimi (takip edilir). Değişiklik SaveAsync ile yazılır.
    Task<Notification?> FindGroupAsync(Guid userId, NotificationKind kind, CancellationToken cancellationToken = default);
    Task SaveAsync(Notification notification, CancellationToken cancellationToken = default);

    // Şirkette bekleyen işi olan birleşen bildirimlerin sahipleri
    Task<List<Guid>> GetOpenGroupUserIdsAsync(Guid companyId, NotificationKind kind, CancellationToken cancellationToken = default);

    // En yeni üstte. beforeId boşsa en baştan, doluysa o bildirimden eskiler.
    Task<List<Notification>> GetPageAsync(Guid userId, bool unreadOnly, Guid? beforeId, int take, CancellationToken cancellationToken = default);

    Task<int> CountUnreadAsync(Guid userId, CancellationToken cancellationToken = default);

    // Zildeki sayı: panel son açıldığından beri gelen ve okunmamış olanlar
    Task<int> CountNewAsync(Guid userId, CancellationToken cancellationToken = default);
    Task MarkSeenAsync(Guid userId, DateTime nowUtc, CancellationToken cancellationToken = default);

    // Bildirim bu kişinin değilse false
    Task<bool> MarkReadAsync(Guid userId, Guid notificationId, DateTime nowUtc, CancellationToken cancellationToken = default);
    Task MarkAllReadAsync(Guid userId, DateTime nowUtc, CancellationToken cancellationToken = default);


    // Gece temizliği: GERÇEKTEN siler, silinen sayısını döner
    Task<int> DeleteOlderThanAsync(DateTime sentBeforeUtc, CancellationToken cancellationToken = default);

}