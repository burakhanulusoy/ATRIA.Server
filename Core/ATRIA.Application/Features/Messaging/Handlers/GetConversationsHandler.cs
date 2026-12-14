using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Calls.Helpers;
using ATRIA.Application.Features.Messaging.Helpers;
using ATRIA.Application.Features.Messaging.Queries;
using ATRIA.Application.Features.Messaging.Results;
using ATRIA.Application.Features.Office.Helpers;
using ATRIA.Application.Features.Office.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using AutoMapper;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Messaging.Handlers;

public class GetConversationsHandler(
    UserManager<AppUser> userManager,
    IRepository<Conversation> conversationRepository,
    IRepository<ConversationMember> memberRepository,
    IMessagingReadService messagingReadService,
    IUserReadService userReadService,
    IPresenceStore presenceStore,
    PresenceService presenceService,
    IMessageEncryptor messageEncryptor,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<GetConversationsQuery, BaseResult<ConversationListResult>>
{
    private const int PreviewLength = 80;

    public async Task<BaseResult<ConversationListResult>> Handle(GetConversationsQuery request, CancellationToken cancellationToken)
    {
        MessagingViewer? viewer = await MessagingViewer.LoadAsync(userManager, currentUser);
        if (viewer is null)
        {
            return BaseResult<ConversationListResult>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        // ---------- 1) SOHBETLER ----------
        // Kanallar: genel + (müdür/İK ise bütün departman kanalları, değilse kendi departmanınınki)
        var channels = await conversationRepository.GetWhereAsync(c =>
            c.Type == ConversationType.CompanyChannel
            || (c.Type == ConversationType.DepartmentChannel && (viewer.IsCompanyAdmin || c.DepartmentId == viewer.DepartmentId)));

        // Özel sohbetler: üyesi olduğu ve "silmediği" sohbetler. Üyeler: karşı tarafı bulmak için.
        var directs = await conversationRepository.GetWhereAsync(
            c => c.Type == ConversationType.Direct && c.Members.Any(m => m.UserId == viewer.UserId && !m.IsHidden),
            c => c.Members);

        List<Guid> channelIds = channels.Select(c => c.Id).ToList();
        List<Guid> allIds = channelIds.Concat(directs.Select(c => c.Id)).ToList();

        // ---------- 2) KANALLA İLK KARŞILAŞMA: başlangıç noktası ----------
        // (Özel sohbetlerde üye satırları sohbetle birlikte oluşuyor; bu sadece kanallar için.)
        // Sorgu içinde kayıt: bilinçli bir istisna; okunmamış sayısının doğru olması için gerekli.
        var myMembers = await memberRepository.GetWhereAsync(m => m.UserId == viewer.UserId && allIds.Contains(m.ConversationId));
        var knownIds = myMembers.Select(m => m.ConversationId).ToHashSet();
        List<Guid> firstSeenIds = channelIds.Where(id => !knownIds.Contains(id)).ToList();

        if (firstSeenIds.Count > 0)
        {
            IReadOnlyDictionary<Guid, long> latest = await messagingReadService.GetLatestSequencesAsync(firstSeenIds, cancellationToken);
            foreach (Guid conversationId in firstSeenIds)
            {
                latest.TryGetValue(conversationId, out long latestSequence);
                memberRepository.Add(new ConversationMember
                {
                    CompanyId = viewer.CompanyId,
                    ConversationId = conversationId,
                    UserId = viewer.UserId,
                    LastReadSequence = latestSequence
                });
            }
            await unitOfWork.SaveChangesAsync(cancellationToken);

            myMembers = await memberRepository.GetWhereAsync(m => m.UserId == viewer.UserId && allIds.Contains(m.ConversationId));
        }

        // ---------- 3) ÖNİZLEME (çözülmüş) ve OKUNMAMIŞ ----------
        var lastMessages = (await messagingReadService.GetLastMessagesAsync(allIds, cancellationToken))
            .Select(m => messageEncryptor.Decrypt(m));
        IReadOnlyDictionary<Guid, int> unreadCounts = await messagingReadService.GetUnreadCountsAsync(viewer.UserId, allIds, cancellationToken);

        var lastById = lastMessages.ToDictionary(m => m.ConversationId);
        var memberById = myMembers.ToDictionary(m => m.ConversationId);

        // ---------- 4) ÖZEL SOHBETLERİN KARŞI TARAFI ----------
        var partnerIdByConversation = directs.ToDictionary(
            c => c.Id,
            c => c.Members.First(m => m.UserId != viewer.UserId).UserId);

        IReadOnlyList<UserCardRow> cards = await userReadService.GetUserCardsAsync(viewer.CompanyId, partnerIdByConversation.Values.ToList(), cancellationToken);
        IReadOnlyDictionary<Guid, bool> online = await presenceStore.GetOnlineUsersAsync(viewer.CompanyId);

        IReadOnlySet<Guid> onLeave = await presenceService.GetUsersOnLeaveTodayAsync(viewer.CompanyId, partnerIdByConversation.Values.ToList(), cancellationToken);
        IReadOnlySet<Guid> inMeeting = await presenceService.GetUsersInMeetingAsync(viewer.CompanyId, partnerIdByConversation.Values.ToList(), cancellationToken);
        IReadOnlySet<Guid> inCall = await presenceService.GetUsersInCallAsync(viewer.CompanyId, partnerIdByConversation.Values.ToList(), cancellationToken);

        var partnerById = new Dictionary<Guid, DirectPartnerResult>();
        foreach (UserCardRow card in cards)
        {
            DirectPartnerResult partner = mapper.Map<DirectPartnerResult>(card);
            bool isOnline = online.TryGetValue(card.Id, out bool isAway);
            partner.Status = PresenceRules.GetEffectiveStatus(onLeave.Contains(card.Id), isOnline, inMeeting.Contains(card.Id), inCall.Contains(card.Id), isAway, card.ChosenStatus);

            partnerById[card.Id] = partner;
        }

        // ---------- 5) SONUÇ ----------
        // (DEĞİŞTİ) Kanallar: üste sabitlenenler önce; sonra genel, kendi departmanı, diğerleri ada göre
        List<ConversationItemResult> channelItems = channels
            .Select(c => BuildItem(c, viewer, lastById, memberById, unreadCounts))
            .OrderByDescending(i => i.IsPinned)
            .ThenBy(i => i.Type == ConversationType.CompanyChannel ? 0 : i.DepartmentId == viewer.DepartmentId ? 1 : 2)
            .ThenBy(i => i.Name)
            .ToList();

        // Özel sohbetler: sabitlenenler üstte, sonra en son mesajlaşılan
        List<ConversationItemResult> directItems = directs
            .Select(c =>
            {
                ConversationItemResult item = BuildItem(c, viewer, lastById, memberById, unreadCounts);
                partnerById.TryGetValue(partnerIdByConversation[c.Id], out DirectPartnerResult? partner);
                item.OtherUser = partner;
                item.CanWrite = partner is not null && !partner.IsAccountClosed;
                return item;
            })
            .OrderByDescending(i => i.IsPinned)
            .ThenByDescending(i => i.LastMessageAt ?? DateTime.MinValue)
            .ToList();

        return BaseResult<ConversationListResult>.Success(new ConversationListResult
        {
            Channels = channelItems,
            Directs = directItems
        });
    }

    private static ConversationItemResult BuildItem(
        Conversation conversation,
        MessagingViewer viewer,
        Dictionary<Guid, LastMessageRow> lastById,
        Dictionary<Guid, ConversationMember> memberById,
        IReadOnlyDictionary<Guid, int> unreadCounts)
    {
        memberById.TryGetValue(conversation.Id, out ConversationMember? member);
        lastById.TryGetValue(conversation.Id, out LastMessageRow? last);
        unreadCounts.TryGetValue(conversation.Id, out int unread);

        // Kişi sohbeti temizlediyse ve sonrasında mesaj yoksa önizleme gösterilmez
        if (last is not null && member is not null && last.Sequence <= member.ClearedBeforeSequence)
        {
            last = null;
        }

        return new ConversationItemResult
        {
            Id = conversation.Id,
            Type = conversation.Type,
            Name = conversation.Name,
            Description = conversation.Description,
            DepartmentId = conversation.DepartmentId,
            LastMessageAt = last?.CreatedAt,
            LastMessageSenderName = last?.Kind == MessageKind.Call ? null : last?.SenderFirstName,   // Arama notunda "Ahmet:" yok
            LastMessagePreview = BuildPreview(last, viewer.UserId),
            UnreadCount = unread,
            IsMuted = member?.IsMuted ?? false,
            IsPinned = member?.IsPinned ?? false,
            CanWrite = ConversationPermissions.CanWrite(conversation, viewer)
        };
    }

    // Listedeki önizleme yazısı. viewerId: listeye bakan kişi (arama notunun metni ona göre değişir).
    private static string? BuildPreview(LastMessageRow? last, Guid viewerId)
    {
        if (last is null)
        {
            return null;
        }

        // Arama notu: bakan kişiye göre ("Cevapsız görüntülü arama" / "Aradınız, cevap yok")
        if (last.Kind == MessageKind.Call && last.Call is not null)
        {
            return CallTexts.Preview(last.Call, viewerId);
        }

        if (last.IsRemoved)
        {
            return "Bu mesaj silindi";
        }

        // Sadece dosya gönderilmişse metin boş: listede "📎 Dosya" görünür
        if (string.IsNullOrEmpty(last.Content))
        {
            return "📎 Dosya";
        }

        string text = last.Content;   // Özel sohbetlerde de burada artık çözülmüş metin var
        return text.Length <= PreviewLength ? text : text[..PreviewLength] + "…";
    }
}