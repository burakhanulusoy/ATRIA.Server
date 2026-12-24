using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.MeetingNotes.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.MeetingNotes.Jobs;

// Hangfire GECİKMELİ işleri: not alma 2 saattir açık (AskAsync), sorudan 5 dakika sonra (StopIfNoAnswerAsync).
// round: işin zamanlandığı tur. Not alma durduysa, yeniden başladıysa ya da "Devam et" dendiyse tur değişmiştir: iş bir şey yapmaz.
public class MeetingNotesContinueJob(
    IBackgroundCompanyScope companyScope,
    IRepository<Meeting> meetingRepository,
    MeetingNotesControl control)
{
    public async Task AskAsync(Guid companyId, Guid meetingId, int round, CancellationToken cancellationToken)
    {
        (Meeting? meeting, MeetingNoteSession? session) = await LoadAsync(companyId, meetingId, round);
        if (meeting is not null && session is { ContinueAskedAt: null })
        {
            await control.AskToContinueAsync(meeting, session, cancellationToken);
        }
    }

    public async Task StopIfNoAnswerAsync(Guid companyId, Guid meetingId, int round, CancellationToken cancellationToken)
    {
        (Meeting? meeting, MeetingNoteSession? session) = await LoadAsync(companyId, meetingId, round);
        if (meeting is not null && session is { ContinueAskedAt: not null })
        {
            await control.StopAsync(meeting, MeetingNoteStopReason.NoAnswer, cancellationToken);
        }
    }

    // Not alma bu turda hâlâ sürmüyorsa ikisi de boş
    private async Task<(Meeting? Meeting, MeetingNoteSession? Session)> LoadAsync(Guid companyId, Guid meetingId, int round)
    {
        companyScope.Enter(companyId);   // Token yok: sorgular bu şirketin kapsamında çalışsın

        Meeting? meeting = await meetingRepository.GetByIdAsync(meetingId, m => m.Participants);
        MeetingNoteSession? session = await control.FindAsync(meetingId);

        return meeting?.Status == MeetingStatus.Live && session?.IsActive == true && session.Round == round
            ? (meeting, session)
            : (null, null);
    }
}