using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Realtime;
using ATRIA.Application.Features.Messaging.Commands;
using ATRIA.Application.Features.Messaging.Helpers;
using ATRIA.Application.Features.Messaging.Results;
using ATRIA.Application.Helpers;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Messaging.Handlers;

public class SendMessageHandler(
    UserManager<AppUser> userManager,
    IRepository<Conversation> conversationRepository,
    IRepository<Message> messageRepository,
    IUserReadService userReadService,
    IMessageEncryptor messageEncryptor,
    IChatAttachmentStorage attachmentStorage,
    MessageResultBuilder messageResultBuilder,
    IMessagingNotifier messagingNotifier,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser) : IRequestHandler<SendMessageCommand, BaseResult<MessageResult>>
{
    private const int SignatureBytes = 16;

    public async Task<BaseResult<MessageResult>> Handle(SendMessageCommand request, CancellationToken cancellationToken)
    {
        MessagingViewer? viewer = await MessagingViewer.LoadAsync(userManager, currentUser);
        if (viewer is null)
        {
            return BaseResult<MessageResult>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        // ---------- 1) SOHBET ve YETKİ ----------
        Conversation? conversation = await conversationRepository.GetByIdAsync(request.ConversationId, c => c.Members);
        if (conversation is null || !ConversationPermissions.CanRead(conversation, viewer))
        {
            return BaseResult<MessageResult>.NotFound("Sohbet bulunamadı.");
        }

        if (!ConversationPermissions.CanWrite(conversation, viewer))
        {
            return BaseResult<MessageResult>.Forbidden("Bu kanala sadece müdür ve İnsan Kaynakları yazabilir.");
        }

        bool isDirect = conversation.Type == ConversationType.Direct;

        if (isDirect)
        {
            Guid otherUserId = conversation.Members.First(m => m.UserId != viewer.UserId).UserId;
            AppUser? other = await userManager.FindByIdAsync(otherUserId.ToString());
            if (other is null || other.Status == AccountStatus.Closed)
            {
                return BaseResult<MessageResult>.Conflict("Bu kişinin hesabı kapatıldığı için mesaj gönderilemez.");
            }
        }

        if (request.ReplyToMessageId.HasValue &&
            !await messageRepository.AnyAsync(m => m.Id == request.ReplyToMessageId.Value && m.ConversationId == conversation.Id))
        {
            return BaseResult<MessageResult>.Fail("ReplyToMessageId", "Yanıtlanan mesaj bu sohbette değil.", ErrorType.Validation);
        }

        // ---------- 2) DOSYALAR: kontrol et, kalıcı klasöre taşı ----------
        var (attachments, error) = await PrepareAttachmentsAsync(request.Attachments, conversation, viewer, cancellationToken);
        if (error is not null)
        {
            return BaseResult<MessageResult>.Fail("Attachments", error, ErrorType.Validation);
        }

        // ---------- 3) KAYDET ----------
        string text = request.Content?.Trim() ?? string.Empty;

        var message = new Message
        {
            CompanyId = viewer.CompanyId,
            ConversationId = conversation.Id,
            Kind = MessageKind.User,
            SenderId = viewer.UserId,
            // Özel sohbet: şifreli (sadece dosya gönderilirken metin boşsa şifrelenecek bir şey yok)
            Content = isDirect && text.Length > 0 ? messageEncryptor.Encrypt(text, conversation.Id) : text,
            IsEncrypted = isDirect && text.Length > 0,
            ReplyToMessageId = request.ReplyToMessageId,
            Attachments = attachments          // Mesajla birlikte, aynı kayıtta eklenir
        };

        messageRepository.Add(message);
        conversation.LastMessageAt = DateTime.UtcNow;

        if (isDirect)
        {
            foreach (ConversationMember member in conversation.Members)
            {
                member.IsHidden = false;
            }
        }

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Veritabanına yazılamadıysa taşınan dosyalar sahipsiz kalmasın
            foreach (MessageAttachment attachment in attachments)
            {
                await attachmentStorage.DeleteAsync(attachment.StorageKey, cancellationToken);
            }
            throw;
        }

        // ---------- 4) SONUÇ ve CANLI YAYIN ----------
        MessageResult result = await messageResultBuilder.BuildOneAsync(message.Id, cancellationToken);

        MessageAudience audience = await MessageAudienceBuilder.ForConversationAsync(userReadService, conversation, viewer.CompanyId, cancellationToken);
        await messagingNotifier.MessageCreatedAsync(audience, result);

        return BaseResult<MessageResult>.Success(result);
    }

    // Her dosya için: S3'te var mı -> gerçek boyut -> ilk baytlar (imza) -> kalıcı klasöre taşı.
    // ÖNCE hepsi kontrol edilir, SONRA taşınır: bir dosya hatalıysa hiçbiri taşınmaz.
    private async Task<(List<MessageAttachment> Attachments, string? Error)> PrepareAttachmentsAsync(
        IReadOnlyList<AttachmentInput>? inputs, Conversation conversation, MessagingViewer viewer, CancellationToken cancellationToken)
    {
        var prepared = new List<MessageAttachment>();
        if (inputs is null || inputs.Count == 0)
        {
            return (prepared, null);
        }

        var checkedFiles = new List<(AttachmentInput Input, string PendingKey, long Size)>();

        foreach (AttachmentInput input in inputs)
        {
            // Yolu API KENDİSİ kurar: başkasının yüklediği dosya burada bulunamaz
            string pendingKey = ChatStorageKeys.Pending(viewer.CompanyId, conversation.Id, viewer.UserId, input.UploadId, input.ContentType);

            StoredObjectInfo? info = await attachmentStorage.GetInfoAsync(pendingKey, cancellationToken);
            if (info is null)
            {
                return (prepared, $"'{input.FileName}' yüklenmemiş ya da süresi dolmuş. Tekrar yükleyin.");
            }

            if (info.SizeInBytes > FileLimits.MaxChatAttachmentSizeBytes)
            {
                await attachmentStorage.DeleteAsync(pendingKey, cancellationToken);
                return (prepared, $"'{input.FileName}' 100 MB'tan büyük.");
            }

            byte[] header = await attachmentStorage.ReadHeaderAsync(pendingKey, SignatureBytes, cancellationToken);
            if (!FileSignatures.Matches(header, input.ContentType))
            {
                await attachmentStorage.DeleteAsync(pendingKey, cancellationToken);
                return (prepared, $"'{input.FileName}' beyan edilen türde değil.");
            }

            checkedFiles.Add((input, pendingKey, info.SizeInBytes));
        }

        // Hepsi geçerli: kalıcı klasöre taşı
        foreach (var file in checkedFiles)
        {
            var attachment = new MessageAttachment
            {
                CompanyId = viewer.CompanyId,
                FileName = Path.GetFileName(file.Input.FileName),
                ContentType = file.Input.ContentType,
                SizeInBytes = file.Size
            };
            attachment.StorageKey = ChatStorageKeys.Final(viewer.CompanyId, conversation.Id, attachment.Id, file.Input.ContentType);

            await attachmentStorage.MoveAsync(file.PendingKey, attachment.StorageKey, cancellationToken);
            prepared.Add(attachment);
        }

        return (prepared, null);
    }
}