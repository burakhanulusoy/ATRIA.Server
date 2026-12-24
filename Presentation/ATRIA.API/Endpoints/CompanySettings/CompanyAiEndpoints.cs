using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.Application.Features.Ai.Commands;
using ATRIA.Application.Features.Ai.Queries;
using MediatR;

namespace ATRIA.API.Endpoints.CompanySettings;

// Şirket yönetimi > Yapay zekâ (onaylı AiConsent2, AiConsentUpdate, CompanySettings2 ve CompanyAiStates tasarımları).
// KİM: Sadece müdür (handler kontrol eder, İK 403 alır). Müdür tutar görmez, sadece yüzde.
public static class CompanyAiEndpoints
{
    public static void MapCompanyAiEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder ai = app.MapGroup("/api/company/ai")
            .WithTags("Company")
            .RequireAuthorization(Policies.ManagerOrHumanResources);


        // GET /api/company/ai
        // NE YAPAR: Yapay zekânın durumu, bu ayki hakkın yüzdesi ve yenilenme günü.
        // ANGULAR: Müdür girince çağır; shouldAskConsent true ise yazıyı kendiliğinden aç.
        ai.MapGet("", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetCompanyAiQuery(), cancellationToken);
            return response.ToHttpResult();
        });


        // GET /api/company/ai/consent-text
        // NE YAPAR: Müdürün kabul edeceği yazı ve sürümü ("Kabul ettiğim yazı" da bunu gösterir).
        //           Müdür eski sürümü kabul etmişse başlık "Yapay zekâ yazısı değişti" olur, yeni maddelerde isNew true gelir.
        // ANGULAR: isNew olan maddenin yanında "Yeni" etiketi (AiConsentUpdate tasarımı).
        ai.MapGet("/consent-text", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetAiConsentTextQuery(), cancellationToken);
            return response.ToHttpResult();
        });


        // POST /api/company/ai/consent   gövde: { "accepted": true, "noticeVersion": 1 }
        // NE YAPAR: "Kabul ediyorum" ya da "Şimdi değil". Kapalıyken "Aç" da aynı yazıyı gösterip bunu çağırır.
        ai.MapPost("/consent", async (DecideAiConsentCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        });


        // POST /api/company/ai/turn-off   (gövde yok)
        // NE YAPAR: "Kapat". Ses gönderimi hemen durur, eski özetler silinmez.
        ai.MapPost("/turn-off", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new TurnOffCompanyAiCommand(), cancellationToken);
            return response.ToHttpResult();
        });


        // POST /api/company/ai/extra-request   gövde: { "note": "..." } (note boş olabilir)
        // NE YAPAR: "Ek kullanım iste": hazır doldurulmuş destek talebi açar. canRequestExtra false ise düğme görünmez.
        // CEVAP: { ticketId, ticketNumber }
        ai.MapPost("/extra-request", async (RequestAiExtraCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        });
    }
}