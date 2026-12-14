using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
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
using System.Globalization;

namespace ATRIA.Application.Features.Messaging.Handlers;

public class GetConversationMembersHandler(
    UserManager<AppUser> userManager,
    IRepository<Conversation> conversationRepository,
    IUserReadService userReadService,
    IPresenceStore presenceStore,
    PresenceService presenceService,
    IMapper mapper,
    ICurrentUserService currentUser) : IRequestHandler<GetConversationMembersQuery, BaseResult<List<ConversationMemberResult>>>
{
    // Türkçe alfabeye göre sıralama (Ç, Ş, İ doğru yerde)
    private static readonly StringComparer TurkishComparer = StringComparer.Create(new CultureInfo("tr-TR"), ignoreCase: true);

    public async Task<BaseResult<List<ConversationMemberResult>>> Handle(GetConversationMembersQuery request, CancellationToken cancellationToken)
    {
        MessagingViewer? viewer = await MessagingViewer.LoadAsync(userManager, currentUser);
        if (viewer is null)
        {
            return BaseResult<List<ConversationMemberResult>>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        Conversation? conversation = await conversationRepository.GetByIdAsync(request.ConversationId, c => c.Members);
        if (conversation is null || !ConversationPermissions.CanRead(conversation, viewer))
        {
            return BaseResult<List<ConversationMemberResult>>.NotFound("Sohbet bulunamadı.");
        }

        // Sohbet türüne göre kimler listelenir
        IReadOnlyList<ConversationMemberRow> rows;
        switch (conversation.Type)
        {
            case ConversationType.CompanyChannel:
                rows = await userReadService.GetConversationMembersAsync(viewer.CompanyId, null, null, cancellationToken);
                break;

            case ConversationType.DepartmentChannel:
                rows = await userReadService.GetConversationMembersAsync(viewer.CompanyId, conversation.DepartmentId, null, cancellationToken);
                break;

            default:
                List<Guid> memberIds = conversation.Members.Select(m => m.UserId).ToList();
                rows = await userReadService.GetConversationMembersAsync(viewer.CompanyId, null, memberIds, cancellationToken);
                break;
        }

        // Anlık durum: çevrimiçi listesi TEK seferde alınır
        IReadOnlyDictionary<Guid, bool> onlineUsers = await presenceStore.GetOnlineUsersAsync(viewer.CompanyId);
        IReadOnlySet<Guid> onLeave = await presenceService.GetUsersOnLeaveTodayAsync(viewer.CompanyId, rows.Select(r => r.Id).ToList(), cancellationToken);
        IReadOnlySet<Guid> inMeeting = await presenceService.GetUsersInMeetingAsync(viewer.CompanyId, rows.Select(r => r.Id).ToList(), cancellationToken);
        IReadOnlySet<Guid> inCall = await presenceService.GetUsersInCallAsync(viewer.CompanyId, rows.Select(r => r.Id).ToList(), cancellationToken);
        var results = new List<ConversationMemberResult>();
        foreach (ConversationMemberRow row in rows)
        {
            ConversationMemberResult result = mapper.Map<ConversationMemberResult>(row);

            if (row.Status == AccountStatus.Closed)
            {
                result.Status = PresenceStatus.Offline;   // Kapalı hesap hep çevrimdışı görünür
            }
            else
            {
                bool isOnline = onlineUsers.TryGetValue(row.Id, out bool isAway);
                result.Status = PresenceRules.GetEffectiveStatus(onLeave.Contains(row.Id), isOnline, inMeeting.Contains(row.Id), inCall.Contains(row.Id), isAway, row.ChosenStatus);

            }

            results.Add(result);
        }

        // Çevrimiçi olanlar üstte, sonra isme göre
        List<ConversationMemberResult> ordered = results
            .OrderBy(r => r.Status == PresenceStatus.Offline)
            .ThenBy(r => r.FullName, TurkishComparer)
            .ToList();

        return BaseResult<List<ConversationMemberResult>>.Success(ordered);
    }
}