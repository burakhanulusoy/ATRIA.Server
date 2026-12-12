using ATRIA.Domain.Enums;

namespace ATRIA.Application.Contracts.Realtime;

// Sunucunun TARAYICIDA çağırdığı metotlar (SignalR "client" metotları).
// Hub<IOfficeClient> böylece metot adlarını bu arayüzden alır; yanlış yazım derleme hatası olur.
// Application katmanında duruyor: ileride handler'lar da (durum değiştirme gibi) aynı arayüzle yayın yapacak.
public interface IOfficeClient
{
    // "Şu kişinin durumu şu oldu". Angular ofis görünümünde ilgili masayı günceller.
    Task PresenceChanged(PresenceChangedMessage message);

    // "Bu katın düzeni değişti". Angular ofis verisini yeniden ister.
    Task LayoutChanged(LayoutChangedMessage message);
}

// Yayın mesajı. Tarayıcıya JSON olarak gider: { "userId": "...", "status": 2 }
public record PresenceChangedMessage(Guid UserId, PresenceStatus Status);

public record LayoutChangedMessage(Guid DepartmentId);