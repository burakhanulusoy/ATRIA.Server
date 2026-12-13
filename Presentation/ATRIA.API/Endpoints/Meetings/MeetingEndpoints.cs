using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Meetings.Commands;
using ATRIA.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.API.Endpoints.Meetings;

// TOPLANTILAR: /api/meetings
// Grubun tamamı giriş yapmış ve bir şirkete bağlı kullanıcılar için (CompanyUser).
// İstisna: LiveKit webhook'u (token'sız gelir, imzasıyla doğrulanır).
public static class MeetingEndpoints
{
    public static void MapMeetingEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder meetings = app.MapGroup("/api/meetings")
            .RequireAuthorization("CompanyUser");

        // POST /api/meetings/livekit-webhook
        // NE YAPAR: LiveKit'in olay bildirimlerini alır (oda açıldı/kapandı, biri bağlandı/ayrıldı).
        //           İmza ve gövde özeti doğrulanır; geçersizse 401 (sahte "toplantı bitti" isteği kabul edilmez).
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

        // =====================================================================
        // SADECE GELİŞTİRME: altyapı testi (2. adımda gerçek "toplantıya katıl" gelince SİLİNECEK)
        // =====================================================================
        IWebHostEnvironment environment = app.ServiceProvider.GetRequiredService<IWebHostEnvironment>();
        if (environment.IsDevelopment())
        {
            // GET /api/meetings/dev/token?room=deneme
            // NE YAPAR: "dev-deneme" adlı LiveKit odasını açar ve giriş yapan kişiye bu odanın biletini verir.
            // KİM: Giriş yapmış herkes (sadece geliştirmede).
            // KULLANAN: wwwroot/dev/meeting-test.html
            meetings.MapGet("/dev/token", async (string room, ILiveKitService liveKit, ICurrentUserService currentUser,
                UserManager<AppUser> userManager, CancellationToken cancellationToken) =>
            {
                if (string.IsNullOrWhiteSpace(room) || room.Length > 40 || !room.All(char.IsLetterOrDigit))
                {
                    return Results.BadRequest("Oda adı 1-40 karakter, sadece harf ve rakam olmalı.");
                }

                AppUser? user = await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString());
                if (user is null)
                {
                    return Results.NotFound();
                }

                string roomName = $"dev-{room}";
                await liveKit.EnsureRoomAsync(roomName, 10, cancellationToken);
                LiveKitJoinInfo joinInfo = liveKit.CreateJoinInfo(roomName, user.Id, user.FullName);

                return Results.Ok(new { roomName, joinInfo.ServerUrl, joinInfo.Token });
            });
        }
    }
}