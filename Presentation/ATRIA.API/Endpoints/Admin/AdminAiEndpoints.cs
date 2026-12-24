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



        // PUT /api/admin/ai/limits
        // gövde: { "trialLimitUsd": 5, "starterLimitUsd": 10, "standardLimitUsd": 25, "enterpriseLimitUsd": 100, "totalLimitUsd": 200, "dailyQuestionLimit": 30 }
        // NE YAPAR: Paketlerin aylık sınırı, toplam sınır ve kişi başı günlük soru. Hemen geçerli olur. Okuması: settings.limits.
        //           Kendi günlük soru sayısı olan şirketler değişmez.
        ai.MapPut("/limits", async (UpdateAiLimitsCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        });


        // POST /api/admin/ai/pause-all   gövde: { "currentPassword": "..." }
        // NE YAPAR: "Hepsini durdur". Yeni istek gitmez, süren toplantının özeti yine çıkar, şirketlerin kendi ayarı değişmez.
        ai.MapPost("/pause-all", async (PauseAllAiCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        });


        // POST /api/admin/ai/resume-all   (gövde yok)
        // NE YAPAR: Her şirket önceki hâline döner; tek tek durdurulmuş olan durdurulmuş kalır.
        ai.MapPost("/resume-all", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new ResumeAllAiCommand(), cancellationToken);
            return response.ToHttpResult();
        });

        // GET /api/admin/ai/costs?month=2026-12-01   (month boşsa bu ay)
        // NE YAPAR: Yapay zekâ masrafları sayfası: özet kartları, şirketler tablosu, günlük grafik, işe/modele/anahtara göre dağılım,
        //           bugün harcaması birden artan şirketler, Asistan cevaplarının beğenilme yüzdesi. Kimin ne sorduğu ve cevaplar burada YOK.
        // ANGULAR: Satır açılınca /costs/companies/{id} istenir. Ay seçici firstMonth'tan bu aya kadar.
        ai.MapGet("/costs", async ([AsParameters] GetAiCostsQuery query, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(query, cancellationToken);
            return response.ToHttpResult();
        });


        // GET /api/admin/ai/costs/companies/{id}?month=2026-12-01
        // NE YAPAR: Tabloda şirkete tıklayınca: gün gün harcama, nereden geldiği, sınır, ek hak, müdürün kararı.
        ai.MapGet("/costs/companies/{id:guid}", async (Guid id, DateOnly? month, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetAiCompanyCostQuery(id, month), cancellationToken);
            return response.ToHttpResult();
        });


        // GET /api/admin/ai/costs/excel?month=2026-12-01
        // NE YAPAR: Seçilen ayın Excel'i, iki sayfa: "Şirketler" ve "Günlük".
        ai.MapGet("/costs/excel", async ([AsParameters] ExportAiCostsQuery query, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(query, cancellationToken);
            return response.ToFileResult();   // Hata varsa JSON hata cevabı, yoksa dosya
        });


        // GET /api/admin/ai/companies/{id}
        // NE YAPAR: Şirketin yapay zekâ durumu, bu ayki harcaması ve hakkı, müdürün kararı, bekleyen ek kullanım isteği.
        ai.MapGet("/companies/{id:guid}", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetCompanyAiDetailQuery(id), cancellationToken);
            return response.ToHttpResult();
        });


        // POST /api/admin/ai/companies/{id}/state   gövde: { "action": "Enable" }
        // NE YAPAR: Enable: aç (müdür kabul edene kadar çalışmaz), Disable: geri al, Pause: durdur, Resume: devam ettir.
        ai.MapPost("/companies/{id:guid}/state", async (Guid id, ChangeCompanyAiStateCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command with { CompanyId = id }, cancellationToken);
            return response.ToHttpResult();
        });


        // PUT /api/admin/ai/companies/{id}/limit   gövde: { "monthlyLimitUsd": 35 }
        // NE YAPAR: Şirkete özel aylık sınır. null: paketin sınırına döner.
        ai.MapPut("/companies/{id:guid}/limit", async (Guid id, SetCompanyAiLimitCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command with { CompanyId = id }, cancellationToken);
            return response.ToHttpResult();
        });

        // PUT /api/admin/ai/companies/{id}/daily-questions   gövde: { "dailyQuestionLimit": 50 }
        // NE YAPAR: Şirkete özel kişi başı günlük soru (1-500). null: ortak sayıya döner. Hemen geçerli olur.
        // ANGULAR: Şirket panelinde "Kişi başı günlük soru"daki "Değiştir" (onaylı OwnerAiQuestionLimit).
        ai.MapPut("/companies/{id:guid}/daily-questions", async (Guid id, SetCompanyDailyQuestionsCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command with { CompanyId = id }, cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/admin/ai/companies/{id}/extra   gövde: { "amountUsd": 10 }
        // NE YAPAR: Sadece bu ay için ek hak. Sınırı dolmuş şirketin yapay zekâsı hemen açılır.
        ai.MapPost("/companies/{id:guid}/extra", async (Guid id, GrantAiExtraCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command with { CompanyId = id }, cancellationToken);
            return response.ToHttpResult();
        });
    }
}