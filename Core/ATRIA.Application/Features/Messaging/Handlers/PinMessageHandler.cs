using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Realtime;
using ATRIA.Application.Features.Messaging.Commands;
using ATRIA.Application.Features.Messaging.Helpers;
using ATRIA.Application.Features.Messaging.Results;
using ATRIA.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Messaging.Handlers;

public class PinMessageHandler(
    UserManager<AppUser> userManager,
    IRepository<Conversation> conversationRepository,
    IRepository<Message> messageRepository,
    IUserReadService userReadService,
    IMessagingNotifier messagingNotifier,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser) : IRequestHandler<PinMessageCommand, BaseResult<PinStateResult>>
{
    private const int MaxPinnedPerConversation = 25;

    public async Task<BaseResult<PinStateResult>> Handle(PinMessageCommand request, CancellationToken cancellationToken)
    {
        MessagingViewer? viewer = await MessagingViewer.LoadAsync(userManager, currentUser);
        if (viewer is null)
        {
            return BaseResult<PinStateResult>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        Conversation? conversation = await conversationRepository.GetByIdAsync(request.ConversationId, c => c.Members);
        if (conversation is null || !ConversationPermissions.CanRead(conversation, viewer))
        {
            return BaseResult<PinStateResult>.NotFound("Sohbet bulunamadı.");
        }

        // Yazabilen sabitleyebilir (genel kanalda sadece müdür ve İK)
        if (!ConversationPermissions.CanWrite(conversation, viewer))
        {
            return BaseResult<PinStateResult>.Forbidden("Bu sohbette mesaj sabitleme yetkiniz yok.");
        }

        Message? message = await messageRepository.GetFirstAsync(m => m.Id == request.MessageId && m.ConversationId == conversation.Id);
        if (message is null)
        {
            return BaseResult<PinStateResult>.NotFound("Mesaj bulunamadı.");
        }

        if (message.RemovedAt is not null)
        {
            return BaseResult<PinStateResult>.Conflict("Silinmiş mesaj sabitlenemez.");
        }

        // Zaten istenen durumdaysa bir şey yapma (aynı istek iki kez gelirse hata vermesin)
        bool isPinned = message.PinnedAt is not null;
        if (request.Pin == isPinned)
        {
            return BaseResult<PinStateResult>.Success(new PinStateResult(message.Id, isPinned, message.PinnedAt));
        }

        if (request.Pin)
        {
            int pinnedCount = await messageRepository.CountAsync(m => m.ConversationId == conversation.Id && m.PinnedAt != null);
            if (pinnedCount >= MaxPinnedPerConversation)
            {
                return BaseResult<PinStateResult>.Conflict($"Bir sohbette en fazla {MaxPinnedPerConversation} mesaj sabitlenebilir.");
            }

            message.PinnedAt = DateTime.UtcNow;
            message.PinnedById = viewer.UserId;
        }
        else
        {
            message.PinnedAt = null;
            message.PinnedById = null;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Sohbeti görenlere sinyal: sabitler listesini yenileyin
        MessageAudience audience = await MessageAudienceBuilder.ForConversationAsync(userReadService, conversation, viewer.CompanyId, cancellationToken);
        await messagingNotifier.PinsChangedAsync(audience, new PinsChangedMessage(conversation.Id, message.Id, request.Pin, viewer.UserId));

        return BaseResult<PinStateResult>.Success(new PinStateResult(message.Id, request.Pin, message.PinnedAt));
    }
}