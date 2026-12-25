using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.Application.Features.Messaging.Commands;
using ATRIA.Application.Features.Messaging.Queries;
using MediatR;

namespace ATRIA.API.Endpoints.Messaging;

// Mesajlaşma: şirketteki herkese açık. Hangi sohbeti kimin göreceği handler'larda (ConversationPermissions).
public static class MessagingEndpoints
{
    public static void MapMessagingEndpoints(this IEndpointRouteBuilder app)
    {
        var conversations = app.MapGroup("/api/conversations")
            .WithTags("Messaging")
            .RequireAuthorization(Policies.CompanyUser);

        // GET /api/conversations : sol menü (kanallar + özel sohbetler)
        conversations.MapGet("", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetConversationsQuery(), cancellationToken);
            return response.ToHttpResult();
        });

        // GET /api/conversations/{id}/messages?beforeSequence=&take=
        conversations.MapGet("/{id:guid}/messages", async (Guid id, long? beforeSequence, int? take, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetMessagesQuery(id, beforeSequence, take), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/conversations/{id}/messages : gövde { "content": "...", "replyToMessageId": null }
        // POST /api/conversations/{id}/messages : gövde { "content": "...", "replyToMessageId": null, "attachments": [...] }
        conversations.MapPost("/{id:guid}/messages", async (Guid id, SendMessageBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new SendMessageCommand(id, body.Content, body.ReplyToMessageId, body.Attachments), cancellationToken);
            return response.ToHttpResult();
        });

        // PUT /api/conversations/{id}/read : gövde { "sequence": 1520 }
        conversations.MapPut("/{id:guid}/read", async (Guid id, MarkReadBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new MarkConversationReadCommand(id, body.Sequence), cancellationToken);
            return response.ToHttpResult();
        });


        // POST /api/conversations/direct : gövde { "userId": "..." } -> sohbet Id'si (varsa mevcut olan)
        conversations.MapPost("/direct", async (StartDirectConversationCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/conversations/{id}/typing : "yazıyorum" (gövde yok)
        conversations.MapPost("/{id:guid}/typing", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new SendTypingCommand(id), cancellationToken);
            return response.ToHttpResult();
        });

        // PUT /api/conversations/{id}/messages/{messageId} : düzenle (gövde { "content": "..." })
        conversations.MapPut("/{id:guid}/messages/{messageId:guid}", async (Guid id, Guid messageId, EditMessageBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new EditMessageCommand(id, messageId, body.Content), cancellationToken);
            return response.ToHttpResult();
        });

        // DELETE /api/conversations/{id}/messages/{messageId} : herkesten sil. Kişi kendi mesajını ilk 24 saatte siler (sonra 409);
        // kanalda müdür, İK ve departman yöneticisi her zaman silebilir. ANGULAR: süresi geçen kendi mesajında menüden kalkar.
        conversations.MapDelete("/{id:guid}/messages/{messageId:guid}", async (Guid id, Guid messageId, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new DeleteMessageCommand(id, messageId), cancellationToken);
            return response.ToHttpResult();
        });

        // PUT /api/conversations/{id}/messages/{messageId}/reactions : tepki ver/geri al (gövde { "emoji": "👍" })
        conversations.MapPut("/{id:guid}/messages/{messageId:guid}/reactions", async (Guid id, Guid messageId, ReactionBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new ToggleReactionCommand(id, messageId, body.Emoji), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/conversations/{id}/clear : sohbeti temizle (sadece benden)
        conversations.MapPost("/{id:guid}/clear", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new ClearConversationCommand(id, false), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/conversations/{id}/hide : sohbeti sil (temizle + listeden kaldır; yeni mesajla geri gelir)
        conversations.MapPost("/{id:guid}/hide", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new ClearConversationCommand(id, true), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/conversations/{id}/attachments/upload-url : gövde { "fileName", "contentType", "sizeInBytes" }
        conversations.MapPost("/{id:guid}/attachments/upload-url", async (Guid id, UploadUrlBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new CreateUploadUrlCommand(id, body.FileName, body.ContentType, body.SizeInBytes), cancellationToken);
            return response.ToHttpResult();
        });

        // PUT /api/conversations/{id}/messages/{messageId}/pin : sabitle
        conversations.MapPut("/{id:guid}/messages/{messageId:guid}/pin", async (Guid id, Guid messageId, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new PinMessageCommand(id, messageId, true), cancellationToken);
            return response.ToHttpResult();
        });

        // DELETE /api/conversations/{id}/messages/{messageId}/pin : sabitlemeyi kaldır
        conversations.MapDelete("/{id:guid}/messages/{messageId:guid}/pin", async (Guid id, Guid messageId, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new PinMessageCommand(id, messageId, false), cancellationToken);
            return response.ToHttpResult();
        });

        // GET /api/conversations/{id}/pins : sabit mesajlar
        conversations.MapGet("/{id:guid}/pins", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetPinnedMessagesQuery(id), cancellationToken);
            return response.ToHttpResult();
        });

        // GET /api/conversations/{id}/members : üyeler ve anlık durumları
        conversations.MapGet("/{id:guid}/members", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetConversationMembersQuery(id), cancellationToken);
            return response.ToHttpResult();
        });

        // GET /api/conversations/{id}/files?beforeSequence= : paylaşılan dosyalar
        conversations.MapGet("/{id:guid}/files", async (Guid id, long? beforeSequence, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetSharedFilesQuery(id, beforeSequence), cancellationToken);
            return response.ToHttpResult();
        });

        // PUT /api/conversations/{id}/settings : gövde { "isMuted": true, "isPinned": null }
        conversations.MapPut("/{id:guid}/settings", async (Guid id, ConversationSettingsBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new UpdateConversationSettingsCommand(id, body.IsMuted, body.IsPinned), cancellationToken);
            return response.ToHttpResult();
        });

    }

    // İstek gövdeleri: sohbet Id'si adresten geliyor, gövdede sadece içerik var
    public record MarkReadBody(long Sequence);

    public record EditMessageBody(string Content);
    public record ReactionBody(string Emoji);
    public record SendMessageBody(string? Content, Guid? ReplyToMessageId, IReadOnlyList<AttachmentInput>? Attachments);
    public record UploadUrlBody(string FileName, string ContentType, long SizeInBytes);
    public record ConversationSettingsBody(bool? IsMuted, bool? IsPinned);
}