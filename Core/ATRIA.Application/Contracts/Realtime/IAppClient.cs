using ATRIA.Application.Features.Messaging.Results;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Contracts.Realtime;

// Sunucunun TARAYICIDA çağırdığı metotlar (SignalR "client" metotları).
// Sunucunun TARAYICIDA çağırdığı metotlar (ofis + mesajlaşma; her modül kendi metotlarını ekler).
// Application katmanında duruyor: ileride handler'lar da (durum değiştirme gibi) aynı arayüzle yayın yapacak.
public interface IAppClient
{
    // "Şu kişinin durumu şu oldu". Angular ofis görünümünde ilgili masayı günceller.
    Task PresenceChanged(PresenceChangedMessage message);

    // "Bu katın düzeni değişti". Angular ofis verisini yeniden ister.
    Task LayoutChanged(LayoutChangedMessage message);
    // Yeni mesaj. Angular açık sohbete ekler, değilse listede rozeti artırır.
    Task MessageCreated(MessageResult message);

    Task ConversationRead(ConversationReadMessage message);
    Task UserTyping(TypingMessage message);

    // Mesaj düzenlendi ya da silindi: Angular ekrandaki mesajı bu yeni hâliyle değiştirir
    Task MessageUpdated(MessageResult message);
    Task ReactionsChanged(ReactionsChangedMessage message);

    Task PinsChanged(PinsChangedMessage message);

    // (YENİ) Bir izin talebinin durumu değişti (açıldı, onaylandı, reddedildi).
    // Angular: "İzinlerim" listesini, "İzin onayları" listesini/takvimini ve menüdeki bekleyen sayısını yeniler.
    // Mesajda kişisel ayrıntı yok; ekran güncel veriyi API'den kendisi ister (yetki kontrolü de orada yapılır).
    Task LeaveRequestChanged(LeaveRequestChangedMessage message);



    // (YENİ) Kişinin izin bakiyesi değişti (İK düzeltmesi ya da yıllık hak değişikliği).
    // Angular: "İzinlerim" ekranındaki bakiye kartını yeniden ister.
    Task LeaveBalanceChanged(LeaveBalanceChangedMessage message);


}

// Yayın mesajı. Tarayıcıya JSON olarak gider: { "userId": "...", "status": 2 }
public record PresenceChangedMessage(Guid UserId, PresenceStatus Status);

public record LayoutChangedMessage(Guid DepartmentId);

// (YENİ) LeaveRequestId: değişen talep. UserId: talep sahibi. Status: yeni durum. Action: ne oldu.
public record LeaveRequestChangedMessage(Guid LeaveRequestId, Guid UserId, LeaveStatus Status, LeaveAction Action);




// (YENİ) UserId: bakiyesi değişen kişi. Year: değişikliğin ilgili olduğu yıl.
public record LeaveBalanceChangedMessage(Guid UserId, int Year);


