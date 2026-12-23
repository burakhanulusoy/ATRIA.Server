using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.API.Security;
using ATRIA.Application.Features.Messaging.Commands;
using ATRIA.Application.Features.Support.Commands;
using ATRIA.Application.Features.Support.Queries;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.API.Endpoints.Support;

// DESTEK: iki taraf aynı talebi görür.
//   /api/support/tickets         → müdür (şirketin bütün talepleri) ve İK (sadece kendi açtıkları)
//   /api/admin/support/tickets   → uygulama sahibi (bütün şirketler, iç notlarla)
//   /api/support/guest-tickets   → giriş yapamayanlar (giriş sayfasındaki form, D2)
// Canlı: SupportTicketChanged, şirket tarafına /hubs/app'ten, uygulama sahibine /hubs/owner'dan.
// Kararlar: proje notları, "Destek talepleri kararları (22 Aralık 2026)".
public static class SupportEndpoints
{
    public static void MapSupportEndpoints(this IEndpointRouteBuilder app)
    {
        MapCompanyEndpoints(app.MapGroup("/api/support/tickets")
            .WithTags("Support")
            .RequireAuthorization(Policies.ManagerOrHumanResources));

        MapOwnerEndpoints(app.MapGroup("/api/admin/support/tickets")
            .WithTags("Admin")
            .RequireAuthorization(Policies.AppOwner));

        // POST /api/support/guest-tickets   gövde { companyCode, fullName, email, message } → { number, maskedEmail }
        // NE YAPAR: Giriş yapamayan kişinin talebi. Token OLMADAN çağrılır; şirket kodu boş olabilir, yanlışsa da cevap aynıdır.
        // ANGULAR: X-Turnstile-Token başlığı (giriş sayfasındaki gibi).
        app.MapPost("/api/support/guest-tickets", async (CreateGuestTicketCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        })
        .WithTags("Support")
        .AllowAnonymous()
        .RequireRateLimiting(RateLimitPolicies.SupportForm)
        .RequireTurnstile();
    }

    // ---------- MÜDÜR VE İK ----------
    private static void MapCompanyEndpoints(RouteGroupBuilder tickets)
    {
        // GET /api/support/tickets?filter=&search=&page=   (filter: All, Open, Resolved)
        tickets.MapGet("", async ([AsParameters] GetSupportTicketsQuery query, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(query, cancellationToken);
            return response.ToHttpResult();
        });

        // GET /api/support/tickets/unread-count → { count }   (menüdeki sayı: kendi taleplerinde okunmamış cevap)
        tickets.MapGet("/unread-count", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetSupportUnreadCountQuery(), cancellationToken);
            return response.ToHttpResult();
        });

        // GET /api/support/tickets/{id}   (yazışma ve dosyalar; dosya bağlantıları 1 saat geçerli)
        tickets.MapGet("/{id:guid}", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetSupportTicketQuery(id), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/support/tickets
        // GÖVDE: { topic, priority, title, description, includeDevice, attachments: [{ uploadId, fileName, contentType }] }
        // CEVAP: { id, number }
        tickets.MapPost("", async (CreateSupportTicketCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/support/tickets/{id}/messages   gövde { content, attachments }. Çözülmüş talep yeniden açılır, kapanmışsa 409.
        tickets.MapPost("/{id:guid}/messages", async (Guid id, SupportReplyBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new ReplySupportTicketCommand(id, body.Content, body.Attachments), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/support/tickets/{id}/resolve   (gövde yok): "Sorun çözüldü"
        tickets.MapPost("/{id:guid}/resolve", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new ResolveSupportTicketCommand(id), cancellationToken);
            return response.ToHttpResult();
        });

        // PUT /api/support/tickets/{id}/read   (gövde yok): talep açılınca Angular çağırır, mavi nokta söner
        tickets.MapPut("/{id:guid}/read", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new MarkSupportTicketReadCommand(id), cancellationToken);
            return response.ToHttpResult();
        });

        MapUploadUrl(tickets);
    }

    // ---------- UYGULAMA SAHİBİ ----------
    private static void MapOwnerEndpoints(RouteGroupBuilder tickets)
    {
        // GET /api/admin/support/tickets?filter=&search=&page=   (filter: All, WaitingForAtria, WaitingForCustomer, Resolved)
        // NE YAPAR: Kartlar ve liste. Cevap bekleyenler önce (acil, sonra en eski).
        tickets.MapGet("", async ([AsParameters] GetSupportAdminTicketsQuery query, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(query, cancellationToken);
            return response.ToHttpResult();
        });

        // GET /api/admin/support/tickets/waiting-count → { waiting, urgent }   (menüdeki sayı)
        tickets.MapGet("/waiting-count", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetSupportWaitingCountQuery(), cancellationToken);
            return response.ToHttpResult();
        });

        // GET /api/admin/support/tickets/{id}   (iç notlar, cihaz ve şirket kartıyla)
        tickets.MapGet("/{id:guid}", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetSupportAdminTicketQuery(id), cancellationToken);
            return response.ToHttpResult();
        });

        // PUT /api/admin/support/tickets/{id}   gövde { topic, priority }
        tickets.MapPut("/{id:guid}", async (Guid id, SupportUpdateBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new UpdateSupportTicketCommand(id, body.Topic, body.Priority), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/admin/support/tickets/{id}/messages   gövde { content, attachments, resolve }
        // Giriş yapamayanın talebinde cevabın metni e-postayla gider, talep kendiliğinden çözülür; dosya eklenemez.
        tickets.MapPost("/{id:guid}/messages", async (Guid id, SupportAdminReplyBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new ReplyAsAtriaCommand(id, body.Content, body.Attachments, body.Resolve), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/admin/support/tickets/{id}/notes   gövde { content }: iç not, müşteriye hiç gitmez
        tickets.MapPost("/{id:guid}/notes", async (Guid id, SupportNoteBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new AddSupportNoteCommand(id, body.Content), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/admin/support/tickets/{id}/resolve   (gövde yok)
        tickets.MapPost("/{id:guid}/resolve", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new ResolveAsAtriaCommand(id), cancellationToken);
            return response.ToHttpResult();
        });

        MapUploadUrl(tickets);
    }

    // POST .../attachments/upload-url   gövde { fileName, contentType, sizeInBytes } → { uploadId, uploadUrl, expiresAt }
    // ANGULAR: dosyayı uploadUrl'e PUT ile yükler (aynı Content-Type), sonra mesajda uploadId'yi gönderir.
    private static void MapUploadUrl(RouteGroupBuilder tickets)
    {
        tickets.MapPost("/attachments/upload-url", async (CreateSupportUploadUrlCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        });
    }

    public record SupportReplyBody(string? Content, IReadOnlyList<AttachmentInput>? Attachments);
    public record SupportAdminReplyBody(string? Content, IReadOnlyList<AttachmentInput>? Attachments, bool Resolve);
    public record SupportNoteBody(string Content);
    public record SupportUpdateBody(SupportTopic Topic, SupportPriority Priority);
}