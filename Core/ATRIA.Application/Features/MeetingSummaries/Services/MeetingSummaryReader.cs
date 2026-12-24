using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.MeetingSummaries.Helpers;
using ATRIA.Application.Features.MeetingSummaries.Models;
using ATRIA.Application.Features.MeetingSummaries.Results;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.MeetingSummaries.Services;

// Özeti ekrana ve PDF'e hazırlar. Yetki kontrolü burada yok: toplantıyı açan (MeetingHistoryAccess) yapar.
public class MeetingSummaryReader(
    IRepository<MeetingSummary> summaryRepository,
    IMeetingReadService meetingReadService,
    IMeetingNotePartStore partStore,
    MeetingSummaryCodec codec)
{
    // meeting: katılımcılarıyla yüklenmiş. Not alma hiç açılmadıysa null.
    public async Task<MeetingSummaryResult?> FindAsync(Meeting meeting, Guid viewerId, CancellationToken cancellationToken)
    {
        MeetingSummary? summary = await summaryRepository.GetFirstAsync(s => s.MeetingId == meeting.Id, s => s.EditedBy);
        if (summary is null)
        {
            return null;
        }

        MeetingSummaryContent? content = summary.Content is null ? null : codec.Read(summary.Content, meeting.Id);

        return new MeetingSummaryResult(
            summary.Status,
            MeetingSummaryTexts.ForStatus(summary.Status),
            summary.ReadyAt,
            content?.Overview,
            content?.Decisions ?? [],
            content?.Topics ?? [],
            content?.OpenIssues ?? [],
            content?.Warnings.Select(MeetingSummaryTexts.ForWarning).ToList() ?? [],
            summary.EditedBy?.FullName,
            summary.EditedAt,
            meeting.OwnerId == viewerId ? await BuildOwnerViewAsync(meeting, summary, cancellationToken) : null);
    }

    private async Task<MeetingSummaryOwnerView> BuildOwnerViewAsync(Meeting meeting, MeetingSummary summary, CancellationToken cancellationToken)
    {
        Dictionary<Guid, MeetingParticipant> absent = meeting.Participants
            .Where(MeetingHistoryPolicy.IsAbsentInvitee)
            .ToDictionary(p => p.UserId);

        IReadOnlyList<MeetingMinutesParticipantRow> people = await meetingReadService.GetMinutesParticipantsAsync(meeting.Id, cancellationToken);

        return new MeetingSummaryOwnerView(
            MeetingSummaryRules.CanEdit(summary, DateTime.UtcNow),
            MeetingSummaryRules.EditUntil(summary),
            summary.Status == MeetingSummaryStatus.Failed && await partStore.HasAnyAsync(meeting.Id, cancellationToken),
            people
                .Where(p => absent.ContainsKey(p.UserId))
                .Select(p => new MeetingAbsenteeResult(p.UserId, $"{p.FirstName} {p.LastName}", p.Title, absent[p.UserId].SummarySharedAt))
                .ToList());
    }
}