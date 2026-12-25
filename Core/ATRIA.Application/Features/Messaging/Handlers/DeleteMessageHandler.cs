using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Realtime;
using ATRIA.Application.Features.Messaging.Commands;
using ATRIA.Application.Features.Messaging.Helpers;
using ATRIA.Application.Features.Messaging.Results;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.Messaging.Handlers;

public class DeleteMessageHandler(
    UserManager<AppUser> userManager,
    IRepository<Conversation> conversationRepository,
    IRepository<Message> messageRepository,
    IRepository<MessageReaction> reactionRepository,
    IRepository<MessageAttachment> attachmentRepository,
    IRepository<Department> departmentRepository,
    IUserReadService userReadService,
    IChatAttachmentStorage attachmentStorage,
    MessageResultBuilder messageResultBuilder,
    IMessagingNotifier messagingNotifier,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    ILogger<DeleteMessageHandler> logger) : IRequestHandler<DeleteMessageCommand, BaseResult<MessageResult>>
{

    // Kişi kendi mesajını sadece bu süre içinde herkesten siler: aylar sonra izini kapatamasın
    private static readonly TimeSpan OwnRemovalWindow = TimeSpan.FromHours(24);

    public async Task<BaseResult<MessageResult>> Handle(DeleteMessageCommand request, CancellationToken cancellationToken)
    {
        MessagingViewer? viewer = await MessagingViewer.LoadAsync(userManager, currentUser);
        if (viewer is null)
        {
            return BaseResult<MessageResult>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        Conversation? conversation = await conversationRepository.GetByIdAsync(request.ConversationId, c => c.Members);
        if (conversation is null || !ConversationPermissions.CanRead(conversation, viewer))
        {
            return BaseResult<MessageResult>.NotFound("Sohbet bulunamadı.");
        }

        Message? message = await messageRepository.GetFirstAsync(m => m.Id == request.MessageId && m.ConversationId == conversation.Id);
        if (message is null)
        {
            return BaseResult<MessageResult>.NotFound("Mesaj bulunamadı.");
        }
        // Arama notu silinemez: iki kişinin ortak kaydı, arayan tek başına "herkesten silemez"
        if (message.Kind == MessageKind.Call)
        {
            return BaseResult<MessageResult>.Conflict("Arama notu silinemez.");
        }


        bool isOwn = message.SenderId == viewer.UserId;

        bool canRemoveOwn = isOwn && DateTime.UtcNow - message.CreatedAt <= OwnRemovalWindow;

        if (!canRemoveOwn && !await CanModerateAsync(conversation, viewer))
        {
            return isOwn
                ? BaseResult<MessageResult>.Conflict("Mesajlar gönderildikten sonra 24 saat içinde herkesten silinebilir.")
                : BaseResult<MessageResult>.Forbidden("Bu mesajı silme yetkiniz yok.");
        }

        if (message.RemovedAt is null)
        {
            // Metin GERÇEKTEN silinir; satır kalır ("Bu mesaj silindi")
            message.Content = string.Empty;
            message.RemovedAt = DateTime.UtcNow;
            message.RemovedById = viewer.UserId;
            message.PinnedAt = null;
            message.PinnedById = null;

            var reactions = await reactionRepository.GetWhereAsync(r => r.MessageId == message.Id);
            foreach (MessageReaction reaction in reactions)
            {
                reactionRepository.Delete(reaction);
            }

            // Dosyalar: kayıtları silinir (soft delete), S3'teki dosyalar kayıttan SONRA silinir
            var attachments = await attachmentRepository.GetWhereAsync(a => a.MessageId == message.Id);
            foreach (MessageAttachment attachment in attachments)
            {
                attachmentRepository.Delete(attachment);
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);

            // Kayıt başarılı; S3'ten silme başarısız olursa işlemi bozmuyoruz, kayda yazıyoruz
            foreach (MessageAttachment attachment in attachments)
            {
                try
                {
                    await attachmentStorage.DeleteAsync(attachment.StorageKey, cancellationToken);
                }
                catch (Exception exception)
                {
                    logger.LogWarning(exception, "Sohbet dosyası S3'ten silinemedi: {Key}", attachment.StorageKey);
                }
            }
        }

        MessageResult result = await messageResultBuilder.BuildOneAsync(message.Id, cancellationToken);

        var audience = await MessageAudienceBuilder.ForConversationAsync(userReadService, conversation, viewer.CompanyId, cancellationToken);
        await messagingNotifier.MessageUpdatedAsync(audience, result);

        return BaseResult<MessageResult>.Success(result);
    }

    // Başkasının mesajını (ve kendi eski mesajını) kim silebilir?
    // Genel kanal: müdür, İK. Departman kanalı: müdür, İK, o departmanın yöneticisi. Özel sohbet: kimse.
    private async Task<bool> CanModerateAsync(Conversation conversation, MessagingViewer viewer)
    {
        switch (conversation.Type)
        {
            case ConversationType.CompanyChannel:
                return viewer.IsCompanyAdmin;

            case ConversationType.DepartmentChannel:
                if (viewer.IsCompanyAdmin)
                {
                    return true;
                }

                Department? department = await departmentRepository.GetByIdAsync(conversation.DepartmentId!.Value);
                return department is not null && department.ManagerId == viewer.UserId;

            default:
                return false;
        }
    }
}