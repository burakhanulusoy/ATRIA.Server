using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Services;
using ATRIA.Application.Features.MeetingMemories.Helpers;
using ATRIA.Application.Features.MeetingMemories.Models;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Application.Features.MeetingSummaries.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.MeetingMemories.Services;

// Soruya en yakın toplantıları bulur. YETKİ iki kez kontrol edilir: sorgu sadece görebildiği toplantıları getirir,
// özet açılmadan önce MeetingHistoryPolicy'ye bir daha sorulur. Göremediği toplantı yapay zekâya hiç gitmez.
public class MeetingMemorySearch(
    MeetingHistoryAccess historyAccess,
    IMeetingReadService meetingReadService,
    IRepository<Meeting> meetingRepository,
    IRepository<MeetingSummary> summaryRepository,
    MeetingSummaryCodec codec,
    AiClient aiClient,
    AiConfiguration configuration,
    IMessageEncryptor encryptor)
{
    private const int MaxMatches = 6;
    private const int LatestMeetings = 2;   // "Son toplantıda..." sorusu için en yeniler her zaman eklenir

    // Sonuç en yakından uzağa sıralı. Boş liste: görebildiği, aranabilir bir toplantı yok.
    public async Task<AiAnswer<IReadOnlyList<RememberedMeeting>>> FindAsync(string search, CancellationToken cancellationToken)
    {
        MeetingHistoryViewer viewer = (await historyAccess.LoadViewerAsync())!;   // Uca sadece şirket kullanıcısı girebilir

        IReadOnlyList<MeetingMemoryRow> memories = await meetingReadService.GetVisibleMemoriesAsync(
            MeetingHistoryPolicy.ToScope(viewer), await configuration.GetSearchIndexNameAsync(), cancellationToken);
        if (memories.Count == 0)
        {
            return new AiAnswer<IReadOnlyList<RememberedMeeting>>([], null);
        }

        AiAnswer<IReadOnlyList<float[]>> vectors = await aiClient.EmbedAsync(viewer.CompanyId, [search], cancellationToken);
        if (!vectors.Succeeded)
        {
            return new AiAnswer<IReadOnlyList<RememberedMeeting>>(null, vectors.Failure);
        }

        List<Guid> meetingIds = Rank(memories, vectors.Value![0]);
        return new AiAnswer<IReadOnlyList<RememberedMeeting>>(await LoadAsync(meetingIds, viewer, cancellationToken), null);
    }

    private List<Guid> Rank(IReadOnlyList<MeetingMemoryRow> memories, float[] question)
    {
        IEnumerable<Guid> closest = memories
            .OrderByDescending(m => MeetingVectors.FindBestMatch(encryptor.Decrypt(m.EncryptedVectors, m.MeetingId), question))
            .ThenByDescending(m => m.StartedAt)
            .Take(MaxMatches)
            .Select(m => m.MeetingId);
        IEnumerable<Guid> latest = memories
            .OrderByDescending(m => m.StartedAt)
            .Take(LatestMeetings)
            .Select(m => m.MeetingId);

        return closest.Union(latest).ToList();
    }

    private async Task<IReadOnlyList<RememberedMeeting>> LoadAsync(
        List<Guid> meetingIds, MeetingHistoryViewer viewer, CancellationToken cancellationToken)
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
            List<MeetingMinutesTaskRow> tasks = canOpenMinutes
                ? (await meetingReadService.GetMinutesTasksAsync(id, cancellationToken)).Where(t => t.ReleasedAt is not null).ToList()
                : [];

            found.Add(new RememberedMeeting(meeting, codec.Read(summaries[id].Content!, id), tasks, canOpenMinutes));
        }

        return found;
    }
}