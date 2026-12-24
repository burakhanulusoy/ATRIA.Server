using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Assistant.Helpers;
using ATRIA.Application.Features.Assistant.Models;
using ATRIA.Application.Features.Assistant.Services;
using ATRIA.Application.Features.MeetingSummaries.Models;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.MeetingSummaries.Services;

// Özetle ilgili Asistan mesajları: kime gider, ne yazar. meeting katılımcılarıyla yüklenmiş olmalı.
public class MeetingSummaryMessenger(AssistantMessenger assistant, IMeetingReadService meetingReadService)
{
    public async Task SendReadyAsync(Meeting meeting, MeetingSummaryContent content, CancellationToken cancellationToken)
    {
        foreach ((Guid userId, AssistantContent message) in await BuildAsync(meeting, content, cancellationToken))
        {
            await assistant.SendAsync(meeting.CompanyId, userId, AssistantMessageKind.MeetingSummary, message);
        }
    }

    // Özet düzeltildi: yeni mesaj gitmez, sohbetteki kart yeni hâlini alır. Kişi mesajı sildiyse bir şey olmaz.
    public async Task ReplaceAsync(Meeting meeting, MeetingSummaryContent content, DateTime sentSince, CancellationToken cancellationToken)
    {
        foreach ((Guid userId, AssistantContent message) in await BuildAsync(meeting, content, cancellationToken))
        {
            await assistant.ReplaceAsync(userId, AssistantMessageKind.MeetingSummary, meeting.Id, sentSince, message);
        }
    }

    public async Task SendFailedAsync(Meeting meeting)
    {
        await assistant.SendAsync(meeting.CompanyId, meeting.OwnerId, AssistantMessageKind.MeetingSummaryFailed,
            AssistantTexts.MeetingSummaryFailed(meeting));
    }

    // Özetin kendisi mesaja yazılmaz, düğmeden açılır: sonradan düzeltilse de kişi güncel hâlini görür
    public async Task SendSharedAsync(Meeting meeting, string sharedByFirstName, IEnumerable<Guid> userIds)
    {
        foreach (Guid userId in userIds)
        {
            await assistant.SendAsync(meeting.CompanyId, userId, AssistantMessageKind.MeetingSummaryShared,
                AssistantTexts.MeetingSummaryShared(meeting, sharedByFirstName));
        }
    }

    // Toplantıya girmiş herkes; çıkarılana gitmez. Herkes kendi görevini görür.
    private async Task<List<(Guid UserId, AssistantContent Message)>> BuildAsync(
        Meeting meeting, MeetingSummaryContent content, CancellationToken cancellationToken)
    {
        ILookup<Guid, MeetingMinutesTaskRow> tasksByPerson = (await meetingReadService.GetMinutesTasksAsync(meeting.Id, cancellationToken))
            .Where(t => t.ReleasedAt is not null)
            .ToLookup(t => t.AssigneeId);

        return meeting.Participants
            .Where(p => p.FirstJoinedAt is not null && p.Status != MeetingParticipantStatus.Removed)
            .Select(p => (p.UserId, AssistantTexts.MeetingSummaryReady(meeting, content, tasksByPerson[p.UserId].ToList())))
            .ToList();
    }
}