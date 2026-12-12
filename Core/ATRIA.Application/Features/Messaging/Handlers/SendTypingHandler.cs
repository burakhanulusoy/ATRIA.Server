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

public class SendTypingHandler(
    UserManager<AppUser> userManager,
    IRepository<Conversation> conversationRepository,
    IUserReadService userReadService,
    IMessagingNotifier messagingNotifier,
    ICurrentUserService currentUser) : IRequestHandler<SendTypingCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(SendTypingCommand request, CancellationToken cancellationToken)
    {
        MessagingViewer? viewer = await MessagingViewer.LoadAsync(userManager, currentUser);
        if (viewer is null)
        {
            return BaseResult<bool>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        Conversation? conversation = await conversationRepository.GetByIdAsync(request.ConversationId, c => c.Members);
        if (conversation is null || !ConversationPermissions.CanRead(conversation, viewer))
        {
            return BaseResult<bool>.NotFound("Sohbet bulunamadı.");
        }

        // Yazamayan biri "yazıyor" da gösteremez (genel kanalda çalışanlar gibi)
        if (!ConversationPermissions.CanWrite(conversation, viewer))
        {
            return BaseResult<bool>.Forbidden("Bu sohbete yazma yetkiniz yok.");
        }

        AppUser? user = await userManager.FindByIdAsync(viewer.UserId.ToString());

        // Mesajla AYNI alıcılar. Gönderen de alır; Angular kendi Id'sini görünce yok sayar.
        MessageAudience audience = await MessageAudienceBuilder.ForConversationAsync(userReadService, conversation, viewer.CompanyId, cancellationToken);
        await messagingNotifier.UserTypingAsync(audience, new TypingMessage(conversation.Id, viewer.UserId, user!.FirstName));

        return BaseResult<bool>.Success(true);
    }
}