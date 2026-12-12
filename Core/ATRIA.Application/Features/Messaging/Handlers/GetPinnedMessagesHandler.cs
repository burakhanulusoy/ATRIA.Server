using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Messaging.Helpers;
using ATRIA.Application.Features.Messaging.Queries;
using ATRIA.Application.Features.Messaging.Results;
using ATRIA.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Messaging.Handlers;

public class GetPinnedMessagesHandler(
    UserManager<AppUser> userManager,
    IRepository<Conversation> conversationRepository,
    IRepository<ConversationMember> memberRepository,
    IRepository<Message> messageRepository,
    IMessagingReadService messagingReadService,
    MessageResultBuilder messageResultBuilder,
    ICurrentUserService currentUser) : IRequestHandler<GetPinnedMessagesQuery, BaseResult<List<PinnedMessageResult>>>
{
    public async Task<BaseResult<List<PinnedMessageResult>>> Handle(GetPinnedMessagesQuery request, CancellationToken cancellationToken)
    {
        MessagingViewer? viewer = await MessagingViewer.LoadAsync(userManager, currentUser);
        if (viewer is null)
        {
            return BaseResult<List<PinnedMessageResult>>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        Conversation? conversation = await conversationRepository.GetByIdAsync(request.ConversationId, c => c.Members);
        if (conversation is null || !ConversationPermissions.CanRead(conversation, viewer))
        {
            return BaseResult<List<PinnedMessageResult>>.NotFound("Sohbet bulunamadı.");
        }

        // Sohbeti temizlediyse temizlik öncesindeki sabitler görünmez
        ConversationMember? member = await memberRepository.GetFirstAsync(m => m.ConversationId == conversation.Id && m.UserId == viewer.UserId);
        long clearedBefore = member?.ClearedBeforeSequence ?? 0;

        // En son sabitlenen en üstte
        List<Message> pinned = (await messageRepository.GetWhereAsync(m =>
                m.ConversationId == conversation.Id && m.PinnedAt != null && m.Sequence > clearedBefore))
            .OrderByDescending(m => m.PinnedAt)
            .ToList();

        // En fazla 25 mesaj: her biri birincil anahtarla okunur, sonra tek seferde ekran sonucuna çevrilir
        var rows = new List<MessageRow>();
        foreach (Message message in pinned)
        {
            MessageRow? row = await messagingReadService.GetMessageAsync(message.Id, cancellationToken);
            if (row is not null)
            {
                rows.Add(row);
            }
        }

        List<MessageResult> messages = await messageResultBuilder.BuildAsync(rows, cancellationToken);
        Dictionary<Guid, MessageResult> messagesById = messages.ToDictionary(m => m.Id);

        var results = new List<PinnedMessageResult>();
        foreach (Message message in pinned)
        {
            if (messagesById.TryGetValue(message.Id, out MessageResult? result))
            {
                results.Add(new PinnedMessageResult
                {
                    Message = result,
                    PinnedAt = message.PinnedAt!.Value,
                    PinnedById = message.PinnedById!.Value
                });
            }
        }

        return BaseResult<List<PinnedMessageResult>>.Success(results);
    }
}