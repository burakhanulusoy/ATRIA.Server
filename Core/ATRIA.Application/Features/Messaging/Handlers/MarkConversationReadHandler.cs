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

public class MarkConversationReadHandler(
    UserManager<AppUser> userManager,
    IRepository<Conversation> conversationRepository,
    IRepository<ConversationMember> memberRepository,
    IMessagingReadService messagingReadService,
    IMessagingNotifier messagingNotifier,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser) : IRequestHandler<MarkConversationReadCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(MarkConversationReadCommand request, CancellationToken cancellationToken)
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

        // Sohbetin son mesajını geçemez (gelecekteki mesajlar baştan "okundu" sayılmasın)
        IReadOnlyDictionary<Guid, long> latest = await messagingReadService.GetLatestSequencesAsync([conversation.Id], cancellationToken);
        latest.TryGetValue(conversation.Id, out long latestSequence);
        long sequence = Math.Min(request.Sequence, latestSequence);

        ConversationMember? member = await memberRepository.GetFirstAsync(m => m.ConversationId == conversation.Id && m.UserId == viewer.UserId);
        if (member is null)
        {
            member = new ConversationMember { CompanyId = viewer.CompanyId, ConversationId = conversation.Id, UserId = viewer.UserId };
            memberRepository.Add(member);
        }

        // Geriye gitmez; ilerlemediyse yayına da gerek yok
        if (sequence <= member.LastReadSequence)
        {
            return BaseResult<bool>.Success(true);
        }

        member.LastReadSequence = sequence;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // (YENİ) Canlı yayın:
        // - Özel sohbet: iki üye (karşı tarafın tikleri maviye döner, benim diğer sekmelerimin rozeti söner)
        // - Kanal: SADECE benim sekmelerim. Kanalda herkese yayın yapmak N² mesaj üretirdi; "kim gördü" sohbet açılırken hesaplanır.
        MessageAudience audience = conversation.Type == ConversationType.Direct
            ? new MessageAudience(viewer.CompanyId, conversation.Members.Select(m => m.UserId).ToList())
            : MessageAudienceBuilder.OnlyUser(viewer.CompanyId, viewer.UserId);

        await messagingNotifier.ConversationReadAsync(audience, new ConversationReadMessage(conversation.Id, viewer.UserId, sequence));

        return BaseResult<bool>.Success(true);
    }
}