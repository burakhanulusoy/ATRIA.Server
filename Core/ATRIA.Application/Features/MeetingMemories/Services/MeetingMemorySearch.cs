using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Services;
using ATRIA.Application.Features.MeetingMemories.Helpers;
using ATRIA.Application.Features.MeetingMemories.Models;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.Meetings.Services;

namespace ATRIA.Application.Features.MeetingMemories.Services;

// Soruya en yakın toplantıları bulur. YETKİ iki kez kontrol edilir: sorgu sadece görebildiği toplantıları getirir,
// RememberedMeetingLoader özeti açmadan bir daha bakar. Göremediği toplantı yapay zekâya hiç gitmez.
public class MeetingMemorySearch(
    MeetingHistoryAccess historyAccess,
    IMeetingReadService meetingReadService,
    RememberedMeetingLoader loader,
    AiClient aiClient,
    AiConfiguration configuration,
    IMessageEncryptor encryptor)
{
    private const int MaxMatches = 6;
    private const int LatestMeetings = 2;   // "Dünkü toplantıda..." sorusu için en yeniler her zaman eklenir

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

        IReadOnlyList<RememberedMeeting> meetings = await loader.LoadAsync(
            Rank(memories, vectors.Value![0]), viewer, withTasks: true, cancellationToken);
        return new AiAnswer<IReadOnlyList<RememberedMeeting>>(meetings, null);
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
}