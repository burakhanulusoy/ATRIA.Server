using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.MeetingSummaries.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.MeetingSummaries.Jobs;

// Hangfire GECİKMELİ işi: toplantı bitince MeetingNotesControl.CloseAsync zamanlar.
// attempt: kaçıncı deneme. Özet çıktıysa ya da vazgeçildiyse iş hiçbir şey yapmaz.
public class MeetingSummaryJob(
    IBackgroundCompanyScope companyScope,
    IRepository<Meeting> meetingRepository,
    IRepository<MeetingSummary> summaryRepository,
    IMeetingNotePartStore partStore,
    MeetingSummaryWriter writer)
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(3);

    public async Task RunAsync(Guid companyId, Guid meetingId, int attempt, CancellationToken cancellationToken)
    {
        companyScope.Enter(companyId);   // Token yok: sorgular bu şirketin kapsamında çalışsın

        Meeting? meeting = await meetingRepository.GetByIdAsync(meetingId, m => m.Participants);
        MeetingSummary? summary = await summaryRepository.GetFirstAsync(s => s.MeetingId == meetingId);
        if (meeting is null || summary?.Status != MeetingSummaryStatus.Preparing)
        {
            return;
        }

        await WaitForLastWordsAsync(meeting, cancellationToken);
        await writer.WriteAsync(meeting, summary, attempt, cancellationToken);
    }

    // Toplantı biterken söylenen son cümleler hâlâ yazıya çevriliyor olabilir
    private async Task WaitForLastWordsAsync(Meeting meeting, CancellationToken cancellationToken)
    {
        DateTime waitUntil = (meeting.EndedAt ?? DateTime.UtcNow) + MeetingNotesLimits.LateAudio;

        while (DateTime.UtcNow < waitUntil && await partStore.HasUnfinishedAsync(meeting.Id, cancellationToken))
        {
            await Task.Delay(PollInterval, cancellationToken);
        }
    }
}