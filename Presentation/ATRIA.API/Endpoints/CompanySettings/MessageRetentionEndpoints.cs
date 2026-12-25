using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.Application.Features.MessageRetention.Commands;
using ATRIA.Application.Features.MessageRetention.Queries;
using MediatR;

namespace ATRIA.API.Endpoints.CompanySettings;

// Şirket bilgileri > Mesajların saklanması (CompanySettings3 ve MessageRetentionStates tasarımları).
// KİM: Müdür. İK sadece durumu görür, diğer uçlarda 403 alır (handler kontrol eder).
public static class MessageRetentionEndpoints
{
    public static void MapMessageRetentionEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder retention = app.MapGroup("/api/company/message-retention")
            .WithTags("Company")
            .RequireAuthorization(Policies.ManagerOrHumanResources);


        // GET /api/company/message-retention
        // NE YAPAR: Süre, silmenin durumu (Active, ShorteningSoon, Paused, ResumingSoon) ve bekleyen değişiklik varsa
        //           başlayacağı gün, silinecek mesaj ve dosya sayısı.
        // ANGULAR: Satırın metni ve düğmeleri state'e göre değişir. canEdit false ise düğme yok.
        //          Paused'da startsOn ve sayılar "Silmeyi yeniden aç" penceresi içindir.
        retention.MapGet("", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetMessageRetentionQuery(), cancellationToken);
            return response.ToHttpResult();
        });


        // GET /api/company/message-retention/preview?years=5
        // NE YAPAR: Bu süre seçilirse ne olacağını söyler, hiçbir şey değiştirmez.
        // ANGULAR: "Süreyi değiştir" penceresinde yıla basınca. change: Shorten (startsOn, sayılar), Extend ya da None (düğme kapalı).
        retention.MapGet("/preview", async (int years, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new PreviewMessageRetentionQuery(years), cancellationToken);
            return response.ToHttpResult();
        });


        // PUT /api/company/message-retention   gövde: { "years": 7 }
        // NE YAPAR: Uzatma hemen geçerli olur, kısaltma 30 gün sonra başlar. Silme durdurulmuşken 409.
        // ANGULAR: "7 yılda kalsın" da bunu şu anki süreyle (years) çağırır: bekleyen kısaltma iptal olur.
        retention.MapPut("", async (ChangeMessageRetentionCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        });


        // POST /api/company/message-retention/pause   (gövde yok)
        // NE YAPAR: "Silmeyi durdur" (dava ya da inceleme). Yeniden açılana kadar hiçbir mesaj süresi dolduğu için silinmez.
        retention.MapPost("/pause", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new PauseMessageDeletionCommand(), cancellationToken);
            return response.ToHttpResult();
        });


        // POST /api/company/message-retention/resume   (gövde yok)
        // NE YAPAR: "Silmeyi yeniden aç". Silme 30 gün sonra başlar, bekleyen kısaltma da o gün geçerli olur.
        retention.MapPost("/resume", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new ResumeMessageDeletionCommand(), cancellationToken);
            return response.ToHttpResult();
        });
    }
}