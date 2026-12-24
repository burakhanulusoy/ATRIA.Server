using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.MeetingSummaries.Helpers;
using ATRIA.Application.Features.MeetingSummaries.Models;
using ATRIA.Application.Features.MeetingSummaries.Results;
using ATRIA.Domain.Entities;

namespace ATRIA.Application.Features.MeetingSummaries.Services;

// Özeti ekrana ve PDF'e hazırlar. Yetki kontrolü burada yok: tutanağı açan (MeetingHistoryAccess) yapar.
public class MeetingSummaryReader(IRepository<MeetingSummary> summaryRepository, MeetingSummaryCodec codec)
{
    // Not alma hiç açılmadıysa null
    public async Task<MeetingSummaryResult?> FindAsync(Guid meetingId)
    {
        MeetingSummary? summary = await summaryRepository.GetFirstAsync(s => s.MeetingId == meetingId);
        if (summary is null)
        {
            return null;
        }

        if (summary.Content is null)
        {
            return new MeetingSummaryResult(summary.Status, MeetingSummaryTexts.ForStatus(summary.Status), null, null, [], [], [], []);
        }

        MeetingSummaryContent content = codec.Read(summary.Content, meetingId);

        return new MeetingSummaryResult(
            summary.Status,
            MeetingSummaryTexts.ForStatus(summary.Status),
            summary.ReadyAt,
            content.Overview,
            content.Decisions,
            content.Topics,
            content.OpenIssues,
            content.Warnings.Select(MeetingSummaryTexts.ForWarning).ToList());
    }
}