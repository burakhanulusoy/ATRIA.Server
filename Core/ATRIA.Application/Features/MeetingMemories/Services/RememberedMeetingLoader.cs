using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.MeetingMemories.Models;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.MeetingSummaries.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.MeetingMemories.Services;

// Toplantı özetlerini Asistan için açan TEK yer. Sorgu zaten sadece görünenleri getirir;
// özet açılmadan önce MeetingHistoryPolicy'ye bir daha sorulur. Gizli toplantı müdüre de açılmaz.
public class RememberedMeetingLoader(
    IRepository<Meeting> meetingRepository,
    IRepository<MeetingSummary> summaryRepository,
    IMeetingReadService meetingReadService,
    MeetingSummaryCodec codec)
{
    // Sonuç meetingIds'in sırasıyla
    public async Task<IReadOnlyList<RememberedMeeting>> LoadAsync(
        List<Guid> meetingIds, MeetingHistoryViewer viewer, bool withTasks, CancellationToken cancellationToken)
    {
        Dictionary<Guid, Meeting> meetings = (await meetingRepository.GetWhereAsync(m => meetingIds.Contains(m.Id), m => m.Participants))
            .Where(m => m.Type != MeetingType.Secret && MeetingHistoryPolicy.CanSeeSummary(m, viewer))
            .ToDictionary(m => m.Id);
        Dictionary<Guid, MeetingSummary> summaries = (await summaryRepository.GetWhereAsync(
                s => meetingIds.Contains(s.MeetingId) && s.Status == MeetingSummaryStatus.Ready))
            .ToDictionary(s => s.MeetingId);

        var found = new List<RememberedMeeting>();
        foreach (Guid id in meetingIds.Where(id => meetings.ContainsKey(id) && summaries.ContainsKey(id)))
        {
            Meeting meeting = meetings[id];
            bool canOpenMinutes = MeetingHistoryPolicy.CanSee(
                meeting, viewer, meeting.Participants.FirstOrDefault(p => p.UserId == viewer.UserId));

            // Özeti sadece paylaşılan kişi görevleri göremez (tutanaktaki kural)
            List<MeetingMinutesTaskRow> tasks = withTasks && canOpenMinutes
                ? (await meetingReadService.GetMinutesTasksAsync(id, cancellationToken)).Where(t => t.ReleasedAt is not null).ToList()
                : [];

            found.Add(new RememberedMeeting(meeting, codec.Read(summaries[id].Content!, id), tasks, canOpenMinutes));
        }

        return found;
    }
}