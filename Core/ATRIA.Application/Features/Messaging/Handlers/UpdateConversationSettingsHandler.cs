using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Messaging.Commands;
using ATRIA.Application.Features.Messaging.Helpers;
using ATRIA.Application.Features.Messaging.Results;
using ATRIA.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Messaging.Handlers;

public class UpdateConversationSettingsHandler(
    UserManager<AppUser> userManager,
    IRepository<Conversation> conversationRepository,
    IRepository<ConversationMember> memberRepository,
    IMessagingReadService messagingReadService,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser) : IRequestHandler<UpdateConversationSettingsCommand, BaseResult<ConversationSettingsResult>>
{
    private const int MaxPinnedConversations = 10;

    public async Task<BaseResult<ConversationSettingsResult>> Handle(UpdateConversationSettingsCommand request, CancellationToken cancellationToken)
    {
        MessagingViewer? viewer = await MessagingViewer.LoadAsync(userManager, currentUser);
        if (viewer is null)
        {
            return BaseResult<ConversationSettingsResult>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        Conversation? conversation = await conversationRepository.GetByIdAsync(request.ConversationId, c => c.Members);
        if (conversation is null || !ConversationPermissions.CanRead(conversation, viewer))
        {
            return BaseResult<ConversationSettingsResult>.NotFound("Sohbet bulunamadı.");
        }

        ConversationMember? member = await memberRepository.GetFirstAsync(m => m.ConversationId == conversation.Id && m.UserId == viewer.UserId);

        // Kanal satırı normalde sohbet listesi açılırken oluşur; yoksa burada oluşturulur.
        // Okundu noktası en son mesaja konur: eski mesajlar birden "okunmamış" görünmesin.
        if (member is null)
        {
            IReadOnlyList<MessageRow> latest = await messagingReadService.GetMessagesAsync(conversation.Id, 0, null, 1, cancellationToken);

            member = new ConversationMember
            {
                CompanyId = viewer.CompanyId,
                ConversationId = conversation.Id,
                UserId = viewer.UserId,
                LastReadSequence = latest.Count > 0 ? latest[^1].Sequence : 0
            };
            memberRepository.Add(member);
        }

        if (request.IsPinned == true && !member.IsPinned)
        {
            int pinnedCount = await memberRepository.CountAsync(m => m.UserId == viewer.UserId && m.IsPinned);
            if (pinnedCount >= MaxPinnedConversations)
            {
                return BaseResult<ConversationSettingsResult>.Conflict($"En fazla {MaxPinnedConversations} sohbet üste sabitlenebilir.");
            }
        }

        if (request.IsMuted.HasValue)
        {
            member.IsMuted = request.IsMuted.Value;
        }

        if (request.IsPinned.HasValue)
        {
            member.IsPinned = request.IsPinned.Value;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<ConversationSettingsResult>.Success(new ConversationSettingsResult(member.IsMuted, member.IsPinned));
    }
}