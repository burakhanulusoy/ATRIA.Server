using ATRIA.API.Extensions;
using ATRIA.Application.Features.Calls.Commands;
using ATRIA.Application.Features.Calls.Queries;
using MediatR;

namespace ATRIA.API.Endpoints.Calls;

// BİREBİR GÖRÜNTÜLÜ ARAMA: /api/calls (özel sohbetten "Görüntülü ara"). Toplantı değil: görev, tutanak, kayıt yok.
// Görüntü ve ses LiveKit'te (oda "call-..."); çalma, açma, reddetme ve bitme SignalR'da:
//   CallIncoming (arananda çalar), CallAccepted (açıldı), CallEnded (bitti). Sohbetteki not MessageCreated ile gelir.
// Kurallar: proje notları, "Birebir görüntülü arama (14 Aralık 2026 kararları)".
public static class CallEndpoints
{
    public static void MapCallEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder calls = app.MapGroup("/api/calls")
            .RequireAuthorization("CompanyUser");

        // POST /api/calls
        // NE YAPAR: Özel sohbetteki kişiyi arar. Cevapta odaya giriş bileti (serverUrl + token): arayan hemen girer,
        //           kendi kamerasını görür, karşı tarafı bekler. Arananın bütün sekmelerine SignalR CallIncoming.
        //           İkisinden birinin zaten çalan ya da süren araması varsa 409.
        // KİM: Özel sohbetin iki üyesi.
        // ANGULAR: Sohbet başlığındaki "Görüntülü ara". 30 saniye sayacı burada başlar; dolunca /cancel.
        // GÖVDE: { "conversationId": "..." }
        calls.MapPost("", async (StartCallCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        });

        // GET /api/calls/current
        // NE YAPAR: Şu an çalan ya da süren aramam (yoksa data: null). Odada olması gerekiyorsa bağlantı bilgisi de gelir.
        // KİM: Her çalışan.
        // ANGULAR: Uygulama açılırken ve sayfa yenilenince: "arıyor" penceresi ya da görüşme ekranı kaldığı yerden.
        calls.MapGet("/current", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetCurrentCallQuery(), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/calls/{id}/accept
        // NE YAPAR: Aramayı açar; cevapta odaya giriş bileti. İki tarafa CallAccepted (diğer sekmelerde çalma durur).
        // KİM: Aranan. ANGULAR: "Arıyor" penceresindeki "Aç".
        calls.MapPost("/{id:guid}/accept", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new AcceptCallCommand(id), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/calls/{id}/decline
        // NE YAPAR: Reddeder. Arayana CallEnded (reason: Declined) -> "Ahmet şu an cevap veremiyor"; sohbete "reddetti" notu.
        // KİM: Aranan. ANGULAR: "Arıyor" penceresindeki "Reddet".
        calls.MapPost("/{id:guid}/decline", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new DeclineCallCommand(id), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/calls/{id}/cancel
        // NE YAPAR: Çalarken vazgeçer (ya da 30 saniye doldu): cevapsız. Arananda okunmamış "Cevapsız görüntülü arama".
        // KİM: Arayan. ANGULAR: "Aranıyor..." ekranındaki "Kapat" ve 30 saniye sayacı.
        calls.MapPost("/{id:guid}/cancel", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new CancelCallCommand(id), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/calls/{id}/end
        // NE YAPAR: Süren görüşmeyi kapatır: ikisi için de biter, sohbete "Görüntülü görüşme · X dk".
        // KİM: İki taraftan biri. ANGULAR: Görüşme ekranındaki "Kapat"; önce bu istek, sonra room.disconnect().
        calls.MapPost("/{id:guid}/end", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new EndCallCommand(id), cancellationToken);
            return response.ToHttpResult();
        });
    }
}