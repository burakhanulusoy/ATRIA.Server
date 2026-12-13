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
        }).AllowAnonymous();
    }

    // ---------- İSTEK GÖVDELERİ ----------
    public record StartMeetingBody(string? Title, MeetingType Type, List<Guid>? InviteeIds);
    public record InviteBody(List<Guid> UserIds);
}