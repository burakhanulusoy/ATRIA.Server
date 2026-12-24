using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.MeetingMemories.Jobs;
using ATRIA.Application.Features.MeetingNotes.Jobs;
using ATRIA.Application.Features.MeetingSummaries.Jobs;
using ATRIA.Domain.Constants;
using Hangfire;

namespace ATRIA.Infrastructure.Services.BackgroundJobs;

// IMeetingNotesScheduler'ın Hangfire ile uygulanışı (HangfireMeetingJobScheduler ile aynı yapı)
public class HangfireMeetingNotesScheduler(IBackgroundJobClient backgroundJobClient) : IMeetingNotesScheduler
{
    public void ScheduleContinueQuestion(Guid companyId, Guid meetingId, int round)
    {
        backgroundJobClient.Schedule<MeetingNotesContinueJob>(
            job => job.AskAsync(companyId, meetingId, round, CancellationToken.None), MeetingNotesLimits.AskEvery);
    }

    public void ScheduleStopIfNoAnswer(Guid companyId, Guid meetingId, int round)
    {
        backgroundJobClient.Schedule<MeetingNotesContinueJob>(
            job => job.StopIfNoAnswerAsync(companyId, meetingId, round, CancellationToken.None), MeetingNotesLimits.AnswerWithin);
    }

    public void ScheduleSummary(Guid companyId, Guid meetingId, int attempt, TimeSpan delay)
    {
        backgroundJobClient.Schedule<MeetingSummaryJob>(
            job => job.RunAsync(companyId, meetingId, attempt, CancellationToken.None), delay);
    }

    public void ScheduleMemory(Guid companyId, Guid meetingId)
    {
        backgroundJobClient.Enqueue<MeetingMemoryJob>(job => job.RunAsync(companyId, meetingId, CancellationToken.None));
    }

    public void RefreshMemories()
    {
        backgroundJobClient.Enqueue<MeetingMemoryJob>(job => job.RefreshAsync(CancellationToken.None));
    }

    public void StopWhereAiIsClosed()
    {
        backgroundJobClient.Enqueue<MeetingNotesAiClosedJob>(job => job.RunAsync(CancellationToken.None));
    }
}