using ATRIA.Application.Base;
using ATRIA.Application.Features.Messaging.Commands;
using ATRIA.Application.Features.Messaging.Results;
using ATRIA.Application.Features.Support.Results;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Support.Commands;

// Müdür ve İK'nın istekleri

// POST /api/support/tickets. Priority boşsa Normal. IncludeDevice: "Cihaz bilgimi de gönder" kutusu.
public record CreateSupportTicketCommand(
    SupportTopic Topic,
    SupportPriority? Priority,
    string Title,
    string Description,
    bool IncludeDevice,
    IReadOnlyList<AttachmentInput>? Attachments) : IRequest<BaseResult<SupportTicketCreatedResult>>, ISupportFiles;

// POST /api/support/tickets/{id}/messages
public record ReplySupportTicketCommand(
    Guid TicketId,
    string? Content,
    IReadOnlyList<AttachmentInput>? Attachments) : IRequest<BaseResult<SupportTicketDetailResult>>, ISupportReply;

// POST /api/support/tickets/{id}/resolve ("Sorun çözüldü")
public record ResolveSupportTicketCommand(Guid TicketId) : IRequest<BaseResult<SupportTicketDetailResult>>;

// PUT /api/support/tickets/{id}/read: açan kişi cevabı okudu
public record MarkSupportTicketReadCommand(Guid TicketId) : IRequest<BaseResult<object>>;

// POST .../attachments/upload-url: dosya için S3 yükleme adresi (müşteri ve uygulama sahibi)
public record CreateSupportUploadUrlCommand(string FileName, string ContentType, long SizeInBytes) : IRequest<BaseResult<UploadUrlResult>>;

// Doğrulayıcıların ortak kuralları için
public interface ISupportFiles
{
    IReadOnlyList<AttachmentInput>? Attachments { get; }
}

public interface ISupportReply : ISupportFiles
{
    string? Content { get; }
}