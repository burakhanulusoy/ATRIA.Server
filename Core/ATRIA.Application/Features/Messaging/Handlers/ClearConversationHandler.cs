using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Messaging.Commands;
using ATRIA.Application.Features.Messaging.Helpers;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Messaging.Handlers;

public class ClearConversationHandler(
    UserManager<AppUser> userManager,
    IRepository<Conversation> conversationRepository,
    IMessagingReadService messagingReadService,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser) : IRequestHandler<ClearConversationCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(ClearConversationCommand request, CancellationToken cancellationToken)
    {
        MessagingViewer? viewer = await MessagingViewer.LoadAsync(userManager, currentUser);
        if (viewer is null)
        {
            return BaseResult<bool>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        // Members takip edilir: kendi satırımız burada değişecek
        Conversation? conversation = await conversationRepository.GetByIdAsync(request.ConversationId, c => c.Members);
        if (conversation is null || !ConversationPermissions.CanRead(conversation, viewer))
        {
            return BaseResult<bool>.NotFound("Sohbet bulunamadı.");
        }

        // Kanallar ortak kayıttır; kimse temizleyemez
        if (conversation.Type != ConversationType.Direct)
        {
            return BaseResult<bool>.Conflict("Kanallar temizlenemez.");
        }

        IReadOnlyDictionary<Guid, long> latest = await messagingReadService.GetLatestSequencesAsync([conversation.Id], cancellationToken);
        latest.TryGetValue(conversation.Id, out long latestSequence);

        // SADECE kendi satırım: karşı tarafın görünümü değişmez
        ConversationMember me = conversation.Members.First(m => m.UserId == viewer.UserId);
        me.ClearedBeforeSequence = latestSequence;                                 // Bu numara ve öncesi bana görünmez
        me.LastReadSequence = Math.Max(me.LastReadSequence, latestSequence);       // Temizlenenler okunmamış sayılmaz
        me.IsHidden = request.HideFromList;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return BaseResult<bool>.Success(true);
    }
}