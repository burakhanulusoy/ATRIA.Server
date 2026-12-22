using ATRIA.Application.Base;
using ATRIA.Application.Features.Messaging.Commands;
using ATRIA.Application.Features.Support.Results;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Support.Commands;

// Uygulama sahibinin istekleri

// POST /api/admin/support/tickets/{id}/messages. Resolve: "Gönder ve çözüldü yap"
public record ReplyAsAtriaCommand(
    Guid TicketId,
    string? Content,
    IReadOnlyList<AttachmentInput>? Attachments,
    bool Resolve) : IRequest<BaseResult<SupportAdminTicketResult>>, ISupportReply;

// POST /api/admin/support/tickets/{id}/notes: müşteri görmez
public record AddSupportNoteCommand(Guid TicketId, string Content) : IRequest<BaseResult<SupportAdminTicketResult>>;

// PUT /api/admin/support/tickets/{id}: yanlış seçilen konu ve önceliği düzeltme
public record UpdateSupportTicketCommand(Guid TicketId, SupportTopic Topic, SupportPriority Priority) : IRequest<BaseResult<SupportAdminTicketResult>>;

// POST /api/admin/support/tickets/{id}/resolve
public record ResolveAsAtriaCommand(Guid TicketId) : IRequest<BaseResult<SupportAdminTicketResult>>;