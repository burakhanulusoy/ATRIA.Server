using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.API.Security;
using ATRIA.Application.Features.Ai.Commands;
using ATRIA.Application.Features.Ai.Queries;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.API.Endpoints.Admin;

// UYGULAMA SAHİBİ: /api/admin/ai. Yapay zekâ ayarları sayfası: anahtar, modeller, bağlantı durumu.
// Kararlar: proje notları, "Yapay zekâ modülü kararları". Tasarımlar: OwnerAiSettings, OwnerAiSettingsStates.
// Şirketlerin sorusu, cevabı ve toplantı içeriği burada YOK.
public static class AdminAiEndpoints
{
    public static void MapAdminAiEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder ai = app.MapGroup("/api/admin/ai")
            .WithTags("Admin")
            .RequireAuthorization(Policies.AppOwner);


        // GET /api/admin/ai/settings
        // NE YAPAR: Sayfanın tamamı: üstteki durum bandı, anahtarlar (son 4 hane ve toplam harcama), dört işin modeli.
        // ANGULAR: Anahtarın kendisi hiçbir cevapta yok. status.isTestMode doluysa "Test modu açık" kutusu.
        //          Yedek listesi: fallbackOptions (seçili ana modeli listeden çıkar).
        ai.MapGet("/settings", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetAiSettingsQuery(), cancellationToken);
            return response.ToHttpResult();
        });


        // POST /api/admin/ai/check   (gövde yok)
        // NE YAPAR: "Bağlantıyı dene": dört modeli hazır örnekle çalıştırır (toplam 1 sentten az), yeni durumu döner.
        // ANGULAR: 30 saniye sürebilir, düğmeyi beklet.
        ai.MapPost("/check", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new CheckAiConnectionCommand(), cancellationToken);
            return response.ToHttpResult();
        });


        // POST /api/admin/ai/keys   gövde: { "name": "...", "apiKey": "...", "currentPassword": "..." }
        // NE YAPAR: Yeni anahtar, 1. adım. Anahtarı dört modelle dener, çalışıyorsa telefona kod gönderir. Henüz hiçbir şey değişmez.
        // CEVAP: { canActivate, message, models: [...], code: { maskedDestination, expiresAt, resendAvailableAt } }
        // ANGULAR: canActivate false ise models listesini göster (hangi model açılmıyor); kod adımına geçme.
        ai.MapPost("/keys", async (AddAiApiKeyCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        })
        .RequireRateLimiting(RateLimitPolicies.VerificationCode);


        // POST /api/admin/ai/keys/resend-code   (gövde yok)
        // NE YAPAR: Onay kodunu tekrar gönderir. Bekleyen anahtar 10 dakika geçerlidir.
        ai.MapPost("/keys/resend-code", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new ResendAiKeyCodeCommand(), cancellationToken);
            return response.ToHttpResult();
        })
        .RequireRateLimiting(RateLimitPolicies.VerificationCode);


        // POST /api/admin/ai/keys/activate   gövde: { "code": "482913" }
        // NE YAPAR: Yeni anahtar, 2. adım: "Bu anahtara geç". Eski anahtarın şifreli değeri silinir, harcaması kalır.
        ai.MapPost("/keys/activate", async (ActivateAiApiKeyCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        });


        // POST /api/admin/ai/models/{job}/test   gövde: { "model": "...", "inputPrice": 2, "outputPrice": 10 }
        // NE YAPAR: Model penceresindeki "Dene": süre, tutar ve örnek sonuç. Hiçbir şey değiştirmez.
        // job: Transcription, Summary, Assistant, Search. outputPrice sadece Summary ve Assistant'ta gerekir.
        ai.MapPost("/models/{job}/test", async (AiJob job, TestAiModelCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command with { Job = job }, cancellationToken);
            return response.ToHttpResult();
        });


        // PUT /api/admin/ai/models/{job}   gövde: { "model": "...", "inputPrice": 2, "outputPrice": 10, "fallbackModel": "..." }
        // NE YAPAR: "Bu modele geç". Yeni model ve yeni yedek geçmeden önce denenir; çalışmazsa hiçbir şey değişmez.
        ai.MapPut("/models/{job}", async (AiJob job, ChangeAiModelCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command with { Job = job }, cancellationToken);
            return response.ToHttpResult();
        });


        // POST /api/admin/ai/models/{job}/revert   (gövde yok)
        // NE YAPAR: "Önceki modele dön". previousModel boşsa düğme görünmez.
        ai.MapPost("/models/{job}/revert", async (AiJob job, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new RevertAiModelCommand(job), cancellationToken);
            return response.ToHttpResult();
        });
    }
}