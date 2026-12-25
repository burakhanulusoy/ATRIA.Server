using ATRIA.Application.Features.Messaging.Results;
using ATRIA.Application.Features.Notifications.Results;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Contracts.Realtime;

// Sunucunun TARAYICIDA çağırdığı metotlar (SignalR "client" metotları); her modül kendi metotlarını ekler.
// Handler'lar bunu doğrudan çağırmaz: I...Notifier arayüzlerini kullanır, yayını API'deki notifier'lar yapar.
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

    // Bir izin talebinin durumu değişti (açıldı, onaylandı, reddedildi).
    // Angular: "İzinlerim" listesini, "İzin onayları" listesini/takvimini ve menüdeki bekleyen sayısını yeniler.
    // Mesajda kişisel ayrıntı yok; ekran güncel veriyi API'den kendisi ister (yetki kontrolü de orada yapılır).
    Task LeaveRequestChanged(LeaveRequestChangedMessage message);

    // Kişinin izin bakiyesi değişti (İK düzeltmesi ya da yıllık hak değişikliği).
    // Angular: "İzinlerim" ekranındaki bakiye kartını yeniden ister.
    Task LeaveBalanceChanged(LeaveBalanceChangedMessage message);


    // ---------- TOPLANTILAR ----------
    // Süren toplantılar değişti (başladı, bitti, biri girdi/çıktı). Angular listeyi API'den yeniden ister
    // (kim neyi görür kuralı API'de; mesajda ayrıntı yok, gizli toplantının bilgisi sadece davetlilere gider).
    Task MeetingsChanged(MeetingsChangedMessage message);

    // Davet edildin: "Zeynep sizi 'Sprint Planlama'ya davet ediyor" penceresi (Katıl / Reddet)
    Task MeetingInvitation(MeetingInvitationMessage message);

    // (Yöneticiye ve kabul edebilenlere) "Ahmet katılmak istiyor": bekleme odası listesi ve bildirim
    Task MeetingJoinRequested(MeetingJoinRequestedMessage message);

    // İstek kabul ya da reddedildi. İstek sahibi kabulde tekrar "katıl" der ve biletini alır;
    // kabul edebilen diğer kişiler bekleme odası listesini günceller.
    Task MeetingJoinRequestDecided(MeetingJoinRequestDecidedMessage message);

    // (Yöneticiye) davetli kişi daveti reddetti
    Task MeetingInvitationDeclined(MeetingInvitationDeclinedMessage message);

    // (İçeridekilere) Yönetici toplantıyı herkes için bitirdi ya da oda kendiliğinden kapandı.
    // Angular odadan çıkar ve "Toplantı sona erdi" gösterir (LiveKit odası da kapanır; bu mesaj ikinci güvence).
    Task MeetingEnded(MeetingEndedMessage message);

    // (Çıkarılan kişiye) "Toplantıdan çıkarıldınız"
    Task MeetingRemoved(MeetingRemovedMessage message);

    // (Kişiye) Yönetici "mikrofonunu açar mısın?" diyor. Mikrofonu kişi kendisi açar.
    Task MeetingUnmuteRequested(MeetingUnmuteRequestedMessage message);

    // (İçeridekilere) Toplantı sohbetinde yeni mesaj
    Task MeetingChatMessageCreated(MeetingChatMessage message);

    // (İçeridekilere) Yönetici değişti: devredildi, eski yönetici ayrıldı ya da bağlantısı kopup 60 saniyede dönmedi.
    // Angular: "Zeynep'in bağlantısı koptu, yönetici artık Ahmet" bildirimi; yeni yöneticiye yönetim düğmeleri gelir.
    Task MeetingOwnerChanged(MeetingOwnerChangedMessage message);

    // (İçeridekilere) Toplantının görev listesi değişti: verildi, onaylandı, reddedildi, düzenlendi, kaldırıldı, iptal istendi.
    // Mesajda ayrıntı yok (red gerekçesi herkese gitmesin): Angular listeyi API'den yeniden ister. Listede kendisine ait
    // yanıt bekleyen görev varsa "Onaylıyorum / Reddet" penceresini, yöneticiyse iptal isteği penceresini açar.
    Task MeetingTasksChanged(MeetingTasksChangedMessage message);


    // (İçeridekilere, yöneticiye ya da kişinin kendisine) Not almanın durumu değişti: başladı, durdu, cevap verildi,
    // "devam etsin mi?" soruldu. Mesajda ayrıntı yok: Angular GET /api/meetings/{id}/notes ile yeniden ister.
    Task MeetingNotesChanged(MeetingNotesChangedMessage message);

    // ---------- GÖREV ONAYI ----------
    // (Onaylayıcılara) Onay bekleyen görev listesi değişti: biri "Yaptım" dedi, geri aldı ya da başka bir onaylayıcı karar verdi.
    // Angular "Onay bekleyen görevler" listesini ve sayacını API'den yeniden ister.
    Task TaskApprovalsChanged(TaskApprovalsChangedMessage message);

    // (Görevin sahibine) Görev onaylandı ya da iade edildi (iade notuyla). Görevlerim yenilenir.
    Task TaskReviewed(TaskReviewedMessage message);

    // ---------- BİREBİR ARAMA ----------
    // (Arananın bütün sekmelerine) Arama geliyor: "Ahmet Yılmaz arıyor" penceresi (Aç / Reddet), zil sesi.
    Task CallIncoming(CallIncomingMessage message);

    // (İki tarafın bütün sekmelerine) Aranan açtı. Arayan görüntüyü bekler; arananın DİĞER sekmelerinde çalma durur.
    Task CallAccepted(CallAcceptedMessage message);

    // (İki tarafın bütün sekmelerine) Arama bitti: reddedildi, vazgeçildi, cevapsız kaldı ya da kapatıldı.
    // Angular pencereyi/odayı kapatır. Reddedildiyse arayana "Ahmet şu an cevap veremiyor".
    // Sohbetteki not ayrıca MessageCreated ile gelir.
    Task CallEnded(CallEndedMessage message);

    // ---------- OTURUM (Profilim P5) ----------
    // (Kişinin bütün sekmelerine) Oturumların değişti: şifre değişti, sıfırlandı ya da hesap kapandı.
    // Angular token'ını yeniler; eski oturumsa yenileme 401 alır ve giriş ekranına döner. Mesajda bilgi yok.
    Task SessionsChanged();


    // (İK'lara ve müdüre) Bir kişi "Bu işlemi ben yapmadım" ile hesabını güvenliğe aldı (Profilim P8).
    // Angular bildirim gösterir, Kişiler listesini ve açıksa kişinin sayfasını yeniler. Ayrıntı API'den okunur.
    Task AccountSecured(AccountSecuredMessage message);

    // ---------- DESTEK (D2) ----------
    // (Talebi açana ve müdürlere) Destek talebi değişti: cevap geldi, çözüldü. Angular listeyi, açıksa talebi ve
    // menüdeki sayıyı API'den yeniden ister. İç notta gönderilmez.
    Task SupportTicketChanged(SupportTicketChangedMessage message);

    // ---------- ATRIA ASİSTAN ----------
    // (Sohbetin sahibine) Asistan sohbeti değişti. Angular rozeti unreadCount yapar, sohbet açıksa mesajları yeniden ister.
    // newMessageTitle doluysa yeni mesaj gelmiştir: sessizde değilse ses çalar ve masaüstü bildirimi çıkar.
    Task AssistantChanged(AssistantChangedMessage message);



    // ---------- ZİL ----------
    // (Bildirimin sahibine) Zil değişti. Angular sayıyı newCount yapar. newNotification doluysa yeni bildirim gelmiştir:
    // panel açıksa en üste eklenir, playSound true ise ses çalar (aynı anda birkaç tane gelirse bir kez). Boşsa panel yenilenir.
    Task NotificationsChanged(NotificationsChangedMessage message);




}

// Yayın mesajı. Tarayıcıya JSON olarak gider: { "userId": "...", "status": 2 }
public record PresenceChangedMessage(Guid UserId, PresenceStatus Status);

public record LayoutChangedMessage(Guid DepartmentId);

// LeaveRequestId: değişen talep. UserId: talep sahibi. Status: yeni durum. Action: ne oldu.
public record LeaveRequestChangedMessage(Guid LeaveRequestId, Guid UserId, LeaveStatus Status, LeaveAction Action);


public record TaskApprovalsChangedMessage(Guid TaskId);
public record TaskReviewedMessage(Guid TaskId, string Title, bool Approved, string? Note, string ReviewerName);

// UserId: bakiyesi değişen kişi. Year: değişikliğin ilgili olduğu yıl.
public record LeaveBalanceChangedMessage(Guid UserId, int Year);

// ---------- TOPLANTILAR ----------
public record MeetingsChangedMessage(Guid MeetingId);
public record MeetingInvitationMessage(Guid MeetingId, string Title, string InvitedByName);
public record MeetingJoinRequestedMessage(Guid MeetingId, Guid UserId, string FullName);
public record MeetingJoinRequestDecidedMessage(Guid MeetingId, Guid UserId, bool Admitted);
public record MeetingInvitationDeclinedMessage(Guid MeetingId, Guid UserId, string FullName);


public record MeetingEndedMessage(Guid MeetingId, MeetingEndReason Reason);
public record MeetingRemovedMessage(Guid MeetingId, string Title);
public record MeetingUnmuteRequestedMessage(Guid MeetingId, string RequestedByName);
public record MeetingChatMessage(Guid MeetingId, Guid MessageId, Guid SenderId, string SenderName, string Content, DateTime SentAt);


public record MeetingOwnerChangedMessage(Guid MeetingId, Guid NewOwnerId, string NewOwnerName, string PreviousOwnerName, MeetingOwnerChangeReason Reason);

public record MeetingTasksChangedMessage(Guid MeetingId);

public record MeetingNotesChangedMessage(Guid MeetingId);


// ---------- BİREBİR ARAMA ----------
public record CallIncomingMessage(Guid CallId, Guid ConversationId, Guid CallerId, string CallerName, string? CallerPhotoUrl);
public record CallAcceptedMessage(Guid CallId);
public record CallEndedMessage(Guid CallId, CallOutcome Outcome, CallEndReason Reason, Guid? EndedById);

// ---------- OTURUM VE HESAP GÜVENLİĞİ ----------
public record AccountSecuredMessage(Guid UserId);

// ---------- DESTEK ----------
public record SupportTicketChangedMessage(Guid TicketId);   // OwnerHub da aynısını gönderir

// ---------- ATRIA ASİSTAN ----------
public record AssistantChangedMessage(int UnreadCount, string? NewMessageTitle, string? NewMessageText);


// ---------- ZİL ----------
public record NotificationsChangedMessage(int NewCount, NotificationResult? NewNotification, bool PlaySound);










