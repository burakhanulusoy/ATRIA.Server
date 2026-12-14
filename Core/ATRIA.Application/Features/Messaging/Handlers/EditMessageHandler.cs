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

namespace ATRIA.Application.Features.Messaging.Handlers;

public class EditMessageHandler(
    UserManager<AppUser> userManager,
    IRepository<Conversation> conversationRepository,
    IRepository<Message> messageRepository,
    IMessagingReadService messagingReadService,
    IUserReadService userReadService,
    IMessageEncryptor messageEncryptor,
    IMessagingNotifier messagingNotifier,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    MessageResultBuilder messageResultBuilder) : IRequestHandler<EditMessageCommand, BaseResult<MessageResult>>
{
    private static readonly TimeSpan EditWindow = TimeSpan.FromMinutes(15);

    public async Task<BaseResult<MessageResult>> Handle(EditMessageCommand request, CancellationToken cancellationToken)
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
        // Arama notu ve Asistan mesajı düzenlenemez (sadece kişinin yazdığı mesaj)
        if (message.Kind != MessageKind.User)
        {
            return BaseResult<MessageResult>.Conflict("Bu mesaj düzenlenemez.");
        }

        // Sadece kendi mesajı; hâlâ yazma yetkisi olmalı (departmanı değiştiyse eski kanaldaki mesajını düzenleyemez)
        if (message.SenderId != viewer.UserId || !ConversationPermissions.CanWrite(conversation, viewer))
        {
            return BaseResult<MessageResult>.Forbidden("Sadece kendi mesajınızı düzenleyebilirsiniz.");
        }

        if (message.RemovedAt is not null)
        {
            return BaseResult<MessageResult>.Conflict("Silinmiş mesaj düzenlenemez.");
        }

        if (DateTime.UtcNow - message.CreatedAt > EditWindow)
        {
            return BaseResult<MessageResult>.Conflict("Mesajlar gönderildikten sonra 15 dakika içinde düzenlenebilir.");
        }

        // Özel sohbette yeni metin de şifreli yazılır (yeni nonce ile)
        string text = request.Content.Trim();
        message.Content = message.IsEncrypted ? messageEncryptor.Encrypt(text, conversation.Id) : text;
        message.EditedAt = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        MessageResult result = await messageResultBuilder.BuildOneAsync(message.Id, cancellationToken);

        var audience = await MessageAudienceBuilder.ForConversationAsync(userReadService, conversation, viewer.CompanyId, cancellationToken);
        await messagingNotifier.MessageUpdatedAsync(audience, result);

        return BaseResult<MessageResult>.Success(result);
    }
}