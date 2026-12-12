using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Contracts.Realtime;
using ATRIA.Application.Features.Messaging.Commands;
using ATRIA.Application.Features.Messaging.Helpers;
using ATRIA.Application.Features.Messaging.Results;
using ATRIA.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Messaging.Handlers;

public class ToggleReactionHandler(
    UserManager<AppUser> userManager,
    IRepository<Conversation> conversationRepository,
    IRepository<Message> messageRepository,
    IRepository<MessageReaction> reactionRepository,
    IMessagingReadService messagingReadService,
    IUserReadService userReadService,
    IMessagingNotifier messagingNotifier,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser) : IRequestHandler<ToggleReactionCommand, BaseResult<IReadOnlyList<ReactionResult>>>
{
    private const int MaxReactionsPerUser = 10;

    public async Task<BaseResult<IReadOnlyList<ReactionResult>>> Handle(ToggleReactionCommand request, CancellationToken cancellationToken)
    {
        MessagingViewer? viewer = await MessagingViewer.LoadAsync(userManager, currentUser);
        if (viewer is null)
        {
            return BaseResult<IReadOnlyList<ReactionResult>>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        // Tepki için OKUMA yetkisi yeter (genel kanalda çalışanlar yazamaz ama tepki verebilir)
        Conversation? conversation = await conversationRepository.GetByIdAsync(request.ConversationId, c => c.Members);
        if (conversation is null || !ConversationPermissions.CanRead(conversation, viewer))
        {
            return BaseResult<IReadOnlyList<ReactionResult>>.NotFound("Sohbet bulunamadı.");
        }

        Message? message = await messageRepository.GetFirstAsync(m => m.Id == request.MessageId && m.ConversationId == conversation.Id);
        if (message is null)
        {
            return BaseResult<IReadOnlyList<ReactionResult>>.NotFound("Mesaj bulunamadı.");
        }

        if (message.RemovedAt is not null)
        {
            return BaseResult<IReadOnlyList<ReactionResult>>.Conflict("Silinmiş mesaja tepki verilemez.");
        }

        // Varsa geri al, yoksa ekle
        MessageReaction? existing = await reactionRepository.GetFirstAsync(r =>
            r.MessageId == message.Id && r.UserId == viewer.UserId && r.Emoji == request.Emoji);

        if (existing is not null)
        {
            reactionRepository.Delete(existing);
        }
        else
        {
            int myCount = await reactionRepository.CountAsync(r => r.MessageId == message.Id && r.UserId == viewer.UserId);
            if (myCount >= MaxReactionsPerUser)
            {
                return BaseResult<IReadOnlyList<ReactionResult>>.Conflict($"Bir mesaja en fazla {MaxReactionsPerUser} tepki verebilirsiniz.");
            }

            reactionRepository.Add(new MessageReaction
            {
                CompanyId = viewer.CompanyId,
                MessageId = message.Id,
                UserId = viewer.UserId,
                Emoji = request.Emoji
            });
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Güncel liste -> sohbetin bütün alıcılarına
        IReadOnlyList<ReactionRow> rows = await messagingReadService.GetReactionsAsync([message.Id], cancellationToken);
        IReadOnlyList<ReactionResult> summary = MessageResultBuilder.Summarize(rows);

        var audience = await MessageAudienceBuilder.ForConversationAsync(userReadService, conversation, viewer.CompanyId, cancellationToken);
        await messagingNotifier.ReactionsChangedAsync(audience, new ReactionsChangedMessage(conversation.Id, message.Id, summary));

        return BaseResult<IReadOnlyList<ReactionResult>>.Success(summary);
    }
}