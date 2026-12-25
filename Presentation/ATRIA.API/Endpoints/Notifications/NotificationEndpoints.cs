using ATRIA.API.Extensions;
using ATRIA.Application.Features.Notifications.Commands;
using ATRIA.Application.Features.Notifications.Queries;
using MediatR;

namespace ATRIA.API.Endpoints.Notifications;

// Zil (onaylı NotificationsPanel, NotificationStates, NotificationList ve OwnerNotifications tasarımları).
// KİM: Giriş yapan herkes (uygulama sahibi dahil), sadece KENDİ bildirimleri. Hiçbir uçta kişi Id'si alınmaz.
// Canlı: SignalR NotificationsChanged { newCount, newNotification, playSound }; uygulama sahibine /hubs/owner'dan.
public static class NotificationEndpoints
{
    public static void MapNotificationEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder notifications = app.MapGroup("/api/notifications").WithTags("Notifications");


        // GET /api/notifications/count
        // NE YAPAR: Zildeki sayı: panel son açıldığından beri gelen, okunmamış bildirimler.
        // ANGULAR: Sayfa açılınca bir kez, sonrası canlı gelir. 0 ise sayı görünmez, 9'dan fazlaysa "9+".
        notifications.MapGet("/count", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetNotificationCountQuery(), cancellationToken);
            return response.ToHttpResult();
        });


        // GET /api/notifications?unreadOnly=&beforeId=&take=
        // NE YAPAR: Bildirimler, en yeni üstte (varsayılan 30). unreadCount: "Okunmamış" sekmesindeki sayı.
        // ANGULAR: Panel açılınca parametresiz; aşağı kaydırınca beforeId = ekrandaki en eski bildirimin id'si.
        //          Basınca açılan yer kind'a göre: Leave... İzinlerim'de targetId'deki talep (hak ve bakiyede targetId boş),
        //          LeaveApprovalsWaiting ve BecameDepartmentManager İzin onayları, ApprovedLeaveCancelled ve TeamLeaveApproved İzin onayları > Takvim,
        //          DepartmentChanged ve TitleChanged Profilim, Password..., Phone... ve EmailChanged Profilim > Güvenlik, MeetingInvitationMissed Toplantılar,
        //          TeamMember... Ofis > departman katı, AccountSecured Kişiler (targetId kişi), SecurityAlert İşlem kaydı (targetId kayıt),
        //          SubscriptionEnding Şirket bilgileri, SupportReplied Destek (targetId talep).
        //          Uygulama sahibinde: Owner...SupportTicket Destek talepleri (targetId talep), OwnerService... Sistem durumu, OwnerSecurityAlert Güvenlik,
        //          OwnerAiProblem Yapay zekâ ayarları, OwnerAiLimit Yapay zekâ masrafları, OwnerSubscriptionEnding Şirketler (targetId şirket)..
        //          Açılan kayıt 404 ya da 403 dönerse "Bu kayıt artık açılamıyor" yazar.
        notifications.MapGet("", async (bool? unreadOnly, Guid? beforeId, int? take, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetNotificationsQuery(unreadOnly ?? false, beforeId, take), cancellationToken);
            return response.ToHttpResult();
        });


        // PUT /api/notifications/seen   (gövde yok)
        // NE YAPAR: Zildeki sayıyı sıfırlar. Bildirimler okunmadı kalır (mavi nokta).
        // ANGULAR: Panel açılınca; panel açıkken yeni bildirim gelince de.
        // CEVAP: { newCount }
        notifications.MapPut("/seen", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new MarkNotificationsSeenCommand(), cancellationToken);
            return response.ToHttpResult();
        });


        // PUT /api/notifications/{id}/read   (gövde yok)
        // NE YAPAR: Bildirimi okundu yapar.
        // ANGULAR: Bildirime basınca, ilgili ekranı açarken.
        // CEVAP: { newCount }
        notifications.MapPut("/{id:guid}/read", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new MarkNotificationReadCommand(id), cancellationToken);
            return response.ToHttpResult();
        });


        // PUT /api/notifications/read-all   (gövde yok)
        // NE YAPAR: "Hepsini okundu yap".
        // CEVAP: { newCount: 0 }
        notifications.MapPut("/read-all", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new MarkAllNotificationsReadCommand(), cancellationToken);
            return response.ToHttpResult();
        });
    }
}