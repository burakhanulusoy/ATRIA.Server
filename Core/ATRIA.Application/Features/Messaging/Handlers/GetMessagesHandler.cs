using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Messaging.Helpers;
using ATRIA.Application.Features.Messaging.Queries;
using ATRIA.Application.Features.Messaging.Results;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Messaging.Handlers;

public class GetMessagesHandler(
    UserManager<AppUser> userManager,
    IRepository<Conversation> conversationRepository,
    IRepository<ConversationMember> memberRepository,
    IMessagingReadService messagingReadService,
    MessageResultBuilder messageResultBuilder,        // Şifre çözme + tepkiler + dosyalar burada
    ICurrentUserService currentUser) : IRequestHandler<GetMessagesQuery, BaseResult<MessagesPageResult>>
{
    private const int DefaultTake = 50;

    public async Task<BaseResult<MessagesPageResult>> Handle(GetMessagesQuery request, CancellationToken cancellationToken)
    {
        // İsteği yapan kişi: şirketi, departmanı, yönetici mi? (currentUser token'dan okur)
        MessagingViewer? viewer = await MessagingViewer.LoadAsync(userManager, currentUser);
        if (viewer is null)
        {
            return BaseResult<MessagesPageResult>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        // Members yüklenir: özel sohbet yetkisi ve karşı tarafın okuma bilgisi üyelerden gelir
        Conversation? conversation = await conversationRepository.GetByIdAsync(request.ConversationId, c => c.Members);
        if (conversation is null || !ConversationPermissions.CanRead(conversation, viewer))
        {
            return BaseResult<MessagesPageResult>.NotFound("Sohbet bulunamadı.");
        }

        // Sohbeti temizlediyse, o noktadan önceki mesajlar gösterilmez
        ConversationMember? member = await memberRepository.GetFirstAsync(m => m.ConversationId == conversation.Id && m.UserId == viewer.UserId);
        long clearedBefore = member?.ClearedBeforeSequence ?? 0;

        // Bir FAZLA istenir: fazlası geldiyse daha eski mesaj var (HasMore)
        int take = request.Take ?? DefaultTake;
        List<MessageRow> rows = (await messagingReadService.GetMessagesAsync(conversation.Id, clearedBefore, request.BeforeSequence, take + 1, cancellationToken)).ToList();

        bool hasMore = rows.Count > take;
        if (hasMore)
        {
            rows.RemoveAt(0);   // Liste eskiden yeniye; fazladan gelen en eski mesaj başta
        }

        // Ekran sonucu: şifre çözülür, eşlenir, tepkiler ve dosyalar eklenir (ortak yardımcı)
        var result = new MessagesPageResult
        {
            Messages = await messageResultBuilder.BuildAsync(rows, cancellationToken),
            HasMore = hasMore
        };

        // ---------- OKUNDU BİLGİLERİ (sadece ilk sayfa: en yeni mesajlar) ----------
        bool isFirstPage = request.BeforeSequence is null;
        if (isFirstPage && rows.Count > 0)
        {
            if (conversation.Type == ConversationType.Direct)
            {
                // Karşı tarafın son okuduğu: Angular benim mesajlarıma tik koyar
                ConversationMember partner = conversation.Members.First(m => m.UserId != viewer.UserId);
                result.PartnerLastReadSequence = partner.LastReadSequence;
            }
            else
            {
                // Kanal: en son mesajı gönderen hariç kaç kişi gördü
                MessageRow last = rows[^1];   // [^1]: listenin son elemanı
                result.LastMessageSeenCount = await messagingReadService.CountSeenAsync(conversation.Id, last.Sequence, last.Sender?.Id, cancellationToken);
            }
        }

        return BaseResult<MessagesPageResult>.Success(result);
    }
}