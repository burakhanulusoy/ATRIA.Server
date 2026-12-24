using ATRIA.API.Extensions;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Meetings.Commands;
using ATRIA.Application.Features.Meetings.Queries;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.API.Endpoints.Meetings;

// TOPLANTILAR: /api/meetings
// Grubun tamamı giriş yapmış ve bir şirkete bağlı kullanıcılar için (CompanyUser).
// İstisna: LiveKit webhook'u (token'sız gelir, imzasıyla doğrulanır).
// Kim neyi görür / açar / kabul eder kuralları: Application/Features/Meetings/Helpers/MeetingPolicy.cs
public static class MeetingEndpoints
{
    public static void MapMeetingEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder meetings = app.MapGroup("/api/meetings")
            .RequireAuthorization("CompanyUser");

        // =====================================================================
        // BAŞLATMA VE LİSTE
        // =====================================================================

        // POST /api/meetings
        // NE YAPAR: Toplantı başlatır. Açan kişi yönetici olur; cevapta odaya giriş bileti (serverUrl + token) var.
        //           Departman toplantısı açanın kendi katında açılır. Gizli toplantıda en az bir davetli zorunlu.
        // KİM: Departman: herkes (departmanı olan). Şirket geneli: müdür ve departman yöneticisi. Gizli: müdür.
        // ANGULAR: Ofis üst çubuğu "Toplantı başlat" penceresi (başlık, tür, davetliler) ve kişi menüsü "Toplantı başlat".
        // GÖVDE: { "title": "Sprint Planlama", "type": "Department", "inviteeIds": ["..."] }
        meetings.MapPost("", async (StartMeetingBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new StartMeetingCommand(body.Title, body.Type, body.InviteeIds), cancellationToken);
            return response.ToHttpResult();
        });

        // GET /api/meetings/live
        // NE YAPAR: Kişinin GÖREBİLDİĞİ süren toplantılar (en yeni üstte): bağlı kişi sayısı, kişinin durumu,
        //           "Katıl" ya da "Katılma isteği gönder" düğmesinin hangisinin görüneceği.
        // KİM: Her çalışan.
        // ANGULAR: Ofis ekranındaki "Süren toplantılar" paneli; SignalR MeetingsChanged gelince yeniden istenir.
        meetings.MapGet("/live", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetLiveMeetingsQuery(), cancellationToken);
            return response.ToHttpResult();
        });

        // GET /api/meetings/{id}
        // NE YAPAR: Toplantı bilgileri; içerideyse katılımcılar ve davetliler; kabul edebiliyorsa bekleme odası.
        // KİM: Toplantıyı görebilen herkes (listeler yetkiye göre dolar).
        // ANGULAR: Toplantı ekranının yan paneli (Katılımcılar / Davetliler / Bekleme odası).
        meetings.MapGet("/{id:guid}", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetMeetingQuery(id), cancellationToken);
            return response.ToHttpResult();
        });

        // =====================================================================
        // KATILMA, DAVET, BEKLEME ODASI
        // =====================================================================

        // POST /api/meetings/{id}/join
        // NE YAPAR: İçerideyse ya da davetliyse bilet döner (isWaiting: false). Davetsizse katılma isteği gönderir,
        //           bekleme odasına düşer (isWaiting: true); kabul edilince SignalR haber verir, bu istek tekrar atılır.
        //           Başka toplantıdaysa ya da toplantı doluysa 409.
        // KİM: Toplantıyı görebilen herkes (gizli toplantıda sadece davetliler).
        // ANGULAR: "Katıl" / "Katılma isteği gönder" düğmesi, davet penceresindeki "Katıl", kabul bildiriminden sonra otomatik.
        meetings.MapPost("/{id:guid}/join", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new JoinMeetingCommand(id), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/meetings/{id}/invite
        // NE YAPAR: Kişileri toplantıya davet eder (başka departmandan da olabilir). Davetlilere SignalR ile pencere açılır.
        //           Cevap: yeni davet edilen kişi sayısı (zaten içeride ya da davetli olanlar atlanır).
        // KİM: Toplantının yöneticisi.
        // ANGULAR: Toplantı ekranı "Davet et" ve ofisteki kişi menüsü "Toplantıya davet et".
        // GÖVDE: { "userIds": ["...", "..."] }
        meetings.MapPost("/{id:guid}/invite", async (Guid id, InviteBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new InviteToMeetingCommand(id, body.UserIds), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/meetings/{id}/decline
        // NE YAPAR: Daveti reddeder; yöneticiye SignalR ile haber gider.
        // KİM: Davet edilen kişi.
        // ANGULAR: Davet penceresindeki "Reddet".
        meetings.MapPost("/{id:guid}/decline", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new DeclineMeetingInvitationCommand(id), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/meetings/{id}/requests/{userId}/admit
        // NE YAPAR: Bekleme odasındaki kişiyi içeri alır; kişinin ekranı SignalR ile haber alıp "katıl"ı kendisi çağırır.
        // KİM: Toplantının yöneticisi; departman toplantısında odadaysa o departmanın yöneticisi.
        // ANGULAR: Bekleme odası listesi ve "Ahmet katılmak istiyor" bildirimindeki "Kabul et".
        meetings.MapPost("/{id:guid}/requests/{userId:guid}/admit", async (Guid id, Guid userId, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new DecideJoinRequestCommand(id, userId, true), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/meetings/{id}/requests/{userId}/reject
        // NE YAPAR: Katılma isteğini reddeder. Kişi isterse tekrar istek gönderebilir.
        // KİM: Kabul ile aynı.
        // ANGULAR: Bekleme odası listesindeki "Reddet".
        meetings.MapPost("/{id:guid}/requests/{userId:guid}/reject", async (Guid id, Guid userId, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new DecideJoinRequestCommand(id, userId, false), cancellationToken);
            return response.ToHttpResult();
        });

        // =====================================================================
        // YÖNETİM (sadece toplantının yöneticisi)
        // =====================================================================

        // POST /api/meetings/{id}/end
        // NE YAPAR: Toplantıyı HERKES İÇİN bitirir: kayıt hemen "bitti" olur, LiveKit odası kapanır, içerideki herkes çıkar.
        //           İçeridekilere SignalR MeetingEnded gider. Toplantı bitince sohbet kalıcı silinir (MeetingCloser).
        //           Kabul edilmiş görevler kişilere düşer. Yanıt bekleyen, reddedilen ya da iptal isteği olan görev varsa 409.
        // KİM: Toplantının yöneticisi.
        // ANGULAR: Yönetici "Ayrıl"a basınca çıkan pencerede "Herkes için bitir" (diğer seçenek "Sadece ayrıl").
        meetings.MapPost("/{id:guid}/end", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new EndMeetingCommand(id), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/meetings/{id}/participants/{userId}/mute
        // NE YAPAR: Kişinin mikrofonunu, kamerasını ya da ekran paylaşımını kapatır. Uzaktan AÇMA yok (kişi kendisi açar).
        //           Cevap: bir şey kapatıldı mı (false: zaten kapalıydı).
        // KİM: Toplantının yöneticisi.
        // ANGULAR: Katılımcı kutusundaki menü: "Sessize al", "Kamerasını kapat", "Ekran paylaşımını durdur".
        // GÖVDE: { "kind": "Microphone" }   (Microphone | Camera | ScreenShare)
        meetings.MapPost("/{id:guid}/participants/{userId:guid}/mute", async (Guid id, Guid userId, MuteBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new MuteParticipantCommand(id, userId, body.Kind), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/meetings/{id}/mute-all
        // NE YAPAR: Yönetici dışındaki herkesin mikrofonunu kapatır. Cevap: kapatılan mikrofon sayısı.
        // KİM: Toplantının yöneticisi.
        // ANGULAR: Katılımcılar panelinin üstündeki "Herkesi sessize al".
        meetings.MapPost("/{id:guid}/mute-all", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new MuteAllCommand(id), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/meetings/{id}/participants/{userId}/ask-unmute
        // NE YAPAR: Kişiye SignalR MeetingUnmuteRequested gider: "Zeynep mikrofonunu açmanı istiyor". Açmak kişiye kalır.
        // KİM: Toplantının yöneticisi.
        // ANGULAR: Sessizdeki katılımcının menüsünde "Mikrofonunu açmasını iste".
        meetings.MapPost("/{id:guid}/participants/{userId:guid}/ask-unmute", async (Guid id, Guid userId, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new AskToUnmuteCommand(id, userId), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/meetings/{id}/participants/{userId}/remove
        // NE YAPAR: Kişiyi toplantıdan çıkarır (içerideki ya da davetli). Odadaysa bağlantısı kesilir, SignalR MeetingRemoved gider.
        //           Tekrar istek gönderemez; yönetici yeniden davet ederse dönebilir.
        // KİM: Toplantının yöneticisi (kendini çıkaramaz).
        // ANGULAR: Katılımcı menüsündeki "Toplantıdan çıkar" (onay penceresiyle).
        meetings.MapPost("/{id:guid}/participants/{userId:guid}/remove", async (Guid id, Guid userId, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new RemoveParticipantCommand(id, userId), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/meetings/{id}/participants/{userId}/make-owner
        // NE YAPAR: Yöneticiliği devreder. Sadece şu an odada olan birine.
        // KİM: Toplantının yöneticisi.
        // ANGULAR: Katılımcı menüsündeki "Yönetici yap".
        meetings.MapPost("/{id:guid}/participants/{userId:guid}/make-owner", async (Guid id, Guid userId, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new TransferOwnershipCommand(id, userId), cancellationToken);
            return response.ToHttpResult();
        });

        // PUT /api/meetings/{id}/capacity
        // NE YAPAR: Kapasiteyi değiştirir (2-50). Odadaki kişi sayısının altına düşürülemez.
        // KİM: Toplantının yöneticisi.
        // ANGULAR: Toplantı ayarlarındaki kapasite kutusu.
        // GÖVDE: { "capacity": 20 }
        meetings.MapPut("/{id:guid}/capacity", async (Guid id, CapacityBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new ChangeMeetingCapacityCommand(id, body.Capacity), cancellationToken);
            return response.ToHttpResult();
        });

        // =====================================================================
        // TOPLANTI İÇİ (içerideki herkes)
        // =====================================================================

        // GET /api/meetings/{id}/messages
        // NE YAPAR: Toplantı sohbetinin tamamı, eskiden yeniye. Yeni mesajlar SignalR MeetingChatMessageCreated ile gelir.
        // KİM: İçerideki herkes.
        // ANGULAR: Toplantı ekranının "Sohbet" paneli açılınca.
        meetings.MapGet("/{id:guid}/messages", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetMeetingMessagesQuery(id), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/meetings/{id}/messages
        // NE YAPAR: Sohbete mesaj yazar; içerideki herkese (yazan dahil) SignalR ile gider.
        //           Toplantı bitince sohbet kalıcı silinir (MeetingCloser).
        // KİM: İçerideki herkes.
        // ANGULAR: Sohbet panelindeki yazma kutusu.
        // GÖVDE: { "content": "Sunumu paylaşıyorum" }
        meetings.MapPost("/{id:guid}/messages", async (Guid id, MessageBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new SendMeetingMessageCommand(id, body.Content), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/meetings/{id}/hand
        // NE YAPAR: El kaldırır ya da indirir. Bilgi LiveKit'te durur (kişinin "hand" özelliği); odadaki herkes ve sonradan
        //           giren görür. Emoji tepkileri bu uca gelmez: tarayıcı LiveKit veri kanalıyla gönderir.
        // KİM: İçerideki herkes (sadece kendi eli).
        // ANGULAR: Alt çubuktaki "El kaldır" düğmesi.
        // GÖVDE: { "raised": true }
        meetings.MapPost("/{id:guid}/hand", async (Guid id, HandBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new SetHandRaisedCommand(id, body.Raised), cancellationToken);
            return response.ToHttpResult();
        });


        // =====================================================================
        // TOPLANTI GÖREVLERİ
        // Görev toplantı sürerken sadece burada durur; toplantı bitince kabul edilenler kişinin Görevlerim'ine düşer.
        // Değişikliklerde içeridekilere SignalR MeetingTasksChanged gider (ayrıntısız): ekran listeyi yeniden ister.
        // Gizli toplantıda görev verilemez (409).
        // =====================================================================

        // GET /api/meetings/{id}/tasks
        // NE YAPAR: Toplantının görev listesi (bekleyen, kabul edilen, reddedilen). Red ve gerekçesi ile iptal istekleri
        //           sadece yöneticiye ve görevin sahibine görünür; başkalarına reddedilen görev "Pending" görünür.
        //           canRespond: "Onaylıyorum / Reddet" penceresi. canRequestCancel: "İptal iste" düğmesi.
        // KİM: İçerideki herkes.
        // ANGULAR: Toplantı ekranının "Görev listesi" paneli; MeetingTasksChanged gelince yeniden istenir.

        meetings.MapGet("/{id:guid}/tasks", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetMeetingTasksQuery(id), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/meetings/{id}/tasks
        // NE YAPAR: Görev verir. Kişi şu an odada olmalı (ya da yöneticinin kendisi: doğrudan kabul sayılır).
        //           dueDate boşsa 5 iş günü sonrası (hafta sonu ve şirket tatilleri atlanır). Cevap: görevin Id'si.
        // KİM: Toplantının yöneticisi.
        // ANGULAR: Görev listesi panelinde kişinin altındaki "Görev ver" formu.
        // GÖVDE: { "assigneeId": "...", "title": "Sunumu hazırla", "note": null, "dueDate": "2026-12-21" }
        meetings.MapPost("/{id:guid}/tasks", async (Guid id, AssignTaskBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new AssignMeetingTaskCommand(id, body.AssigneeId, body.Title, body.Note, body.DueDate), cancellationToken);
            return response.ToHttpResult();
        });

        // PUT /api/meetings/{id}/tasks/{taskId}
        // NE YAPAR: Görevi düzenler ya da başkasına verir; görev tekrar onaya düşer. Reddedilmiş görev aynen gönderilirse
        //           "tekrar sor" demektir.
        // KİM: Toplantının yöneticisi.
        // ANGULAR: Görev kartındaki "Düzenle", "Başkasına ver" ve reddedilen görevdeki "Tekrar sor".
        // GÖVDE: { "assigneeId": "...", "title": "...", "note": null, "dueDate": "2026-12-21" }
        meetings.MapPut("/{id:guid}/tasks/{taskId:guid}", async (Guid id, Guid taskId, UpdateTaskBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new UpdateMeetingTaskCommand(id, taskId, body.AssigneeId, body.Title, body.Note, body.DueDate), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/meetings/{id}/tasks/{taskId}/accept
        // NE YAPAR: "Onaylıyorum". KİM: Görevin sahibi. ANGULAR: Görev penceresi.
        meetings.MapPost("/{id:guid}/tasks/{taskId:guid}/accept", async (Guid id, Guid taskId, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new RespondToMeetingTaskCommand(id, taskId, true, null), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/meetings/{id}/tasks/{taskId}/reject
        // NE YAPAR: "Reddet" (gerekçe zorunlu; sadece yönetici görür). KİM: Görevin sahibi. ANGULAR: Görev penceresi.
        // GÖVDE: { "reason": "Bu hafta izindeyim" }
        meetings.MapPost("/{id:guid}/tasks/{taskId:guid}/reject", async (Guid id, Guid taskId, ReasonBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new RespondToMeetingTaskCommand(id, taskId, false, body.Reason), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/meetings/{id}/tasks/{taskId}/withdraw
        // NE YAPAR: Görevi kaldırır (bekleyen, kabul edilmiş ya da reddedilmiş). Silinmez, tutanakta "kaldırıldı" kalır.
        // KİM: Toplantının yöneticisi. ANGULAR: Görev kartındaki "Kaldır".
        meetings.MapPost("/{id:guid}/tasks/{taskId:guid}/withdraw", async (Guid id, Guid taskId, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new WithdrawMeetingTaskCommand(id, taskId), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/meetings/{id}/tasks/{taskId}/cancel-request
        // NE YAPAR: Kabul edilmiş görevin iptalini ister (gerekçe zorunlu). Yöneticiye pencere açılır.
        // KİM: Görevin sahibi (yönetici değilse). ANGULAR: Kendi görev kartındaki "İptal iste".
        // GÖVDE: { "reason": "Bu işi Ayşe zaten yapıyor" }
        meetings.MapPost("/{id:guid}/tasks/{taskId:guid}/cancel-request", async (Guid id, Guid taskId, ReasonBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new RequestMeetingTaskCancelCommand(id, taskId, body.Reason), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/meetings/{id}/tasks/{taskId}/cancel-request/approve   ve   .../decline
        // NE YAPAR: İptal isteğine karar. Kabul: görev "kişinin isteğiyle kaldırıldı". Red: görev kişide kalır.
        // KİM: Toplantının yöneticisi. ANGULAR: "Ahmet görevin iptalini istiyor" penceresi.
        meetings.MapPost("/{id:guid}/tasks/{taskId:guid}/cancel-request/approve", async (Guid id, Guid taskId, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new DecideMeetingTaskCancelCommand(id, taskId, true), cancellationToken);
            return response.ToHttpResult();
        });

        meetings.MapPost("/{id:guid}/tasks/{taskId:guid}/cancel-request/decline", async (Guid id, Guid taskId, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new DecideMeetingTaskCancelCommand(id, taskId, false), cancellationToken);
            return response.ToHttpResult();
        });


        // =====================================================================
        // LIVEKIT WEBHOOK
        // =====================================================================

        // POST /api/meetings/livekit-webhook
        // NE YAPAR: LiveKit'in olay bildirimlerini alır (biri bağlandı/ayrıldı, oda kapandı) ve toplantının canlı
        //           durumunu veritabanına işler. İmza ve gövde özeti doğrulanır; geçersizse 401.
        // KİM: Sadece LiveKit sunucusu. Bizim JWT'miz yok, bu yüzden AllowAnonymous; güvenliği LiveKit imzası sağlar.
        // ANGULAR: Kullanmaz.
        meetings.MapPost("/livekit-webhook", async (HttpRequest request, ILiveKitService liveKit, IMediator mediator, CancellationToken cancellationToken) =>
        {
            // İmza, gövdenin SHA-256 özetini de içerir: gövde HAM haliyle (değiştirilmeden) okunmalı
            using var buffer = new MemoryStream();
            await request.Body.CopyToAsync(buffer, cancellationToken);

            LiveKitWebhookEvent? webhookEvent = liveKit.ParseWebhook(buffer.ToArray(), request.Headers.Authorization.ToString());
            if (webhookEvent is null)
            {
                return Results.Unauthorized();
            }

            await mediator.Send(new ProcessLiveKitWebhookCommand(webhookEvent), cancellationToken);
            return Results.Ok();
        }).AllowAnonymous()
        .DisableRateLimiting();   // LiveKit bir toplantıda saniyede çok olay gönderebilir; sınır dışı


        // POST /api/meetings/{id}/leave
        // NE YAPAR: "Ayrıl". Yöneticiyse yöneticilik HEMEN sıradaki kişiye geçer (müdür > departman yöneticisi > açan >
        //           odada en uzun süredir olan); cevap yeni yöneticinin Id'si. Değilse bir şey yapmaz (cevap null).
        //           Odadan çıkışın kendisini tarayıcı yapar (LiveKit bağlantısını kapatır); süre ve durum webhook'la yazılır.
        // KİM: İçerideki herkes.
        // ANGULAR: "Ayrıl" ve yöneticinin penceresindeki "Sadece ayrıl": önce bu istek, sonra room.disconnect().
        meetings.MapPost("/{id:guid}/leave", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new LeaveMeetingCommand(id), cancellationToken);
            return response.ToHttpResult();
        });

        // =====================================================================
        // GEÇMİŞ VE TUTANAK (sadece biten toplantılar)
        // Kim görür (14 Aralık 2026 kararları): müdür hepsini; İK gizliler hariç hepsini; departman yöneticisi kendi
        // departmanının toplantılarını ve katıldıklarını; çalışan sadece katıldıklarını (odaya en az bir kez girdiği).
        // Gizli toplantıyı bittikten sonra SADECE müdür görür (katılımcılar da göremez).
        // Kurallar: Application/Features/Meetings/Helpers/MeetingHistoryPolicy.cs
        // =====================================================================

        // GET /api/meetings/history?from=2026-11-15&to=2026-12-14&type=Department&departmentId=...&search=sprint&page=1
        // NE YAPAR: Biten toplantılar, en yeni üstte, 10'arlı sayfa: süre, katılımcı ve görev sayısı.
        //           Tarih verilmezse son 30 gün; aralık en fazla 12 ay. departmentId sadece departman toplantılarını süzer.
        // KİM: Her çalışan (gördükleri yetkiye göre).
        // ANGULAR: "Toplantılar" tablosu; her satırda "Tutanak" bağlantısı. Departman seçici müdür ve İK'da.
        meetings.MapGet("/history", async ([AsParameters] GetMeetingHistoryQuery query, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(query, cancellationToken);
            return response.ToHttpResult();
        });

        // GET /api/meetings/history/export?from=...&to=...&type=...&departmentId=...&search=...
        // NE YAPAR: Tablonun Excel'i (ekrandaki filtre, sayfasız), iki sayfa: "Görevler" (kişilere düşen görevler, canlı durum,
        //           yapıldığı gün, geç yapıldı) ve "Toplantılar" (tarih, açan, katılımcı, süre, görev sayısı).
        // KİM: Müdür, İK ve departman yöneticisi (çalışan 403).
        // ANGULAR: Toplantılar tablosundaki "Excel" düğmesi.
        meetings.MapGet("/history/export", async ([AsParameters] ExportMeetingHistoryQuery query, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(query, cancellationToken);
            return response.ToFileResult();
        });

        // GET /api/meetings/{id}/minutes
        // NE YAPAR: Tutanak: toplantı bilgisi, katılımcılar (katıldı / çıkarıldı / davet edildi, katılmadı; ilk giriş, süre),
        //           görevler (canlı durum, geç yapıldı) ve görev olayları. Olayların hepsini (red gerekçesi, iptal istekleri)
        //           müdür, İK, departman yöneticisi, açan ve son yönetici görür (showsAllTaskEvents: true); diğerleri
        //           sadece kendi görevlerinin olaylarını. Süren toplantıda 409.
        // ANGULAR: Tablodaki "Tutanak" bağlantısının açtığı yan panel. SignalR MeetingNotesChanged gelince yeniden iste
        //          (özet hazır oldu ya da çıkarılamadı).
        // KİM: Toplantıyı geçmişte görebilen herkes (göremeyene 404).
        // ANGULAR: Tablodaki "Tutanak" bağlantısının açtığı yan panel. SignalR MeetingNotesChanged gelince yeniden iste
        //          (özet hazır oldu ya da çıkarılamadı).
        meetings.MapGet("/{id:guid}/minutes", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetMeetingMinutesQuery(id), cancellationToken);
            return response.ToHttpResult();
        });

        // GET /api/meetings/{id}/minutes/pdf
        // NE YAPAR: Tutanağın PDF'i: panelde görünenin aynısı, üstte şirket logosu.
        // KİM: Tutanağı görebilen herkes.
        // ANGULAR: Tutanak panelindeki "PDF indir".
        meetings.MapGet("/{id:guid}/minutes/pdf", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new ExportMeetingMinutesQuery(id), cancellationToken);
            return response.ToFileResult();
        });


    }

    // ---------- İSTEK GÖVDELERİ ----------
    public record StartMeetingBody(string? Title, MeetingType Type, List<Guid>? InviteeIds);
    public record InviteBody(List<Guid> UserIds);
    public record MuteBody(MeetingTrackKind Kind);
    public record CapacityBody(int Capacity);
    public record MessageBody(string Content);
    public record HandBody(bool Raised);
    public record AssignTaskBody(Guid AssigneeId, string Title, string? Note, DateOnly? DueDate);
    public record UpdateTaskBody(Guid AssigneeId, string Title, string? Note, DateOnly DueDate);
    public record ReasonBody(string Reason);
}

