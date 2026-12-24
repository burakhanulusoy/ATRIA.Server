using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.MeetingNotes.Services;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Application.Features.MeetingSummaries.Helpers;
using ATRIA.Application.Features.MeetingSummaries.Models;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.MeetingSummaries.Services;

// Biten toplantının özetini çıkarır, kaydeder, katılanlara Asistan'dan gönderir ve konuşma metnini siler.
public class MeetingSummaryWriter(
    IMeetingNotePartStore partStore,
    IMeetingReadService meetingReadService,
    MeetingNotesControl notes,
    MeetingNoteConsents consents,
    MeetingSummarizer summarizer,
    MeetingSummaryCodec codec,
    MeetingSummaryMessenger messenger,
    IMessageEncryptor encryptor,
    MeetingNotificationService notifications,
    IMeetingNotesScheduler scheduler,
    IUnitOfWork unitOfWork)
{
    // Her denemede ana model, olmazsa yedek model denenir (AiClient)
    private const int MaxAttempts = 3;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMinutes(2);

    // meeting: katılımcılarıyla yüklenmiş, summary: hazırlanıyor durumunda ve takip edilen satır
    public async Task WriteAsync(Meeting meeting, MeetingSummary summary, int attempt, CancellationToken cancellationToken)
    {
        IReadOnlyList<MeetingSpeechRow> speech = await partStore.GetSpeechAsync(meeting.Id, cancellationToken);
        AiAnswer<MeetingSummaryDraft> answer = await summarizer.SummarizeAsync(
            meeting.CompanyId, await BuildTranscriptAsync(meeting, speech, cancellationToken), cancellationToken);

        if (!answer.Succeeded)
        {
            await RetryOrGiveUpAsync(meeting, summary, attempt, cancellationToken);
            return;
        }

        MeetingSummaryDraft draft = answer.Value!;
        if (draft.IsEmpty)
        {
            summary.Status = MeetingSummaryStatus.NotEnoughSpeech;
            await SaveAsync(meeting, cancellationToken);
        }
        else
        {
            MeetingSummaryContent content = await AddWarningsAsync(meeting, draft, speech);
            summary.Status = MeetingSummaryStatus.Ready;
            summary.Content = codec.Write(content, meeting.Id);
            summary.ReadyAt = DateTime.UtcNow;
            await SaveAsync(meeting, cancellationToken);
            await messenger.SendReadyAsync(meeting, content, cancellationToken);
            scheduler.ScheduleMemory(meeting.CompanyId, meeting.Id);
        }

        await partStore.DeleteForMeetingAsync(meeting.Id, cancellationToken);
    }

    // Net duyulmayan parça özete girmez
    private async Task<MeetingTranscript> BuildTranscriptAsync(
        Meeting meeting, IReadOnlyList<MeetingSpeechRow> speech, CancellationToken cancellationToken)
    {
        List<SpokenLine> lines = speech
            .Where(s => s.EncryptedText is not null && !s.IsUnclear)
            .Select(s => new SpokenLine(s.SpeakerName, s.SpokenAt, encryptor.Decrypt(s.EncryptedText!, meeting.Id)))
            .ToList();

        List<string> taskTitles = (await meetingReadService.GetMinutesTasksAsync(meeting.Id, cancellationToken))
            .Where(t => t.ReleasedAt is not null)
            .Select(t => t.Title)
            .ToList();

        IReadOnlyList<string> participants = await partStore.GetParticipantNamesAsync(meeting.Id, cancellationToken);
        return new MeetingTranscript(meeting.Title, participants, taskTitles, lines);
    }

    private async Task<MeetingSummaryContent> AddWarningsAsync(Meeting meeting, MeetingSummaryDraft draft, IReadOnlyList<MeetingSpeechRow> speech)
    {
        MeetingNoteSession session = (await notes.FindAsync(meeting.Id))!;   // Özet satırı ancak not alma açıldıysa vardır
        IReadOnlyList<MeetingSummaryWarning> warnings = MeetingSummaryWarnings.Find(
            meeting, session, await consents.GetCurrentAsync(meeting.Id), speech);

        return new MeetingSummaryContent(draft.Overview, draft.Decisions, draft.Topics, draft.OpenIssues, warnings);
    }

    // Son denemede de olmadıysa sadece toplantı yöneticisine haber verilir. Konuşma metni silinmez: yeniden denenebilir.
    private async Task RetryOrGiveUpAsync(Meeting meeting, MeetingSummary summary, int attempt, CancellationToken cancellationToken)
    {
        if (attempt < MaxAttempts)
        {
            scheduler.ScheduleSummary(meeting.CompanyId, meeting.Id, attempt + 1, RetryDelay * attempt);
            return;
        }

        summary.Status = MeetingSummaryStatus.Failed;
        await SaveAsync(meeting, cancellationToken);
        await messenger.SendFailedAsync(meeting);
    }

    // Tutanağı açık olanların ekranı yenilensin
    private async Task SaveAsync(Meeting meeting, CancellationToken cancellationToken)
    {
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await notifications.NotesChangedAsync(meeting);
    }
}