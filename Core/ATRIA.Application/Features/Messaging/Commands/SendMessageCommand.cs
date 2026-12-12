using ATRIA.Application.Base;
using ATRIA.Application.Features.Messaging.Results;
using MediatR;

namespace ATRIA.Application.Features.Messaging.Commands;

// Metin ve/veya dosyalar. Sadece dosya gönderilirken metin boş olabilir.
public record SendMessageCommand(
    Guid ConversationId,
    string? Content,
    Guid? ReplyToMessageId,
    IReadOnlyList<AttachmentInput>? Attachments) : IRequest<BaseResult<MessageResult>>;

// Yüklenmiş bir dosya: yükleme adresiyle gelen UploadId + dosyanın adı ve türü (yükleme adresi istenirkenki ile aynı)
public record AttachmentInput(Guid UploadId, string FileName, string ContentType);