using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Calls.Jobs;
using Hangfire;

namespace ATRIA.Infrastructure.Services.BackgroundJobs;

// ICallJobScheduler'ın Hangfire ile uygulanışı (HangfireMeetingJobScheduler ile aynı yapı).
// Panel (sadece geliştirmede): /hangfire > Jobs > Scheduled.
public class HangfireCallJobScheduler(IBackgroundJobClient backgroundJobClient) : ICallJobScheduler
{
    public void ScheduleRingTimeoutCheck(Guid companyId, Guid callId, TimeSpan delay)
    {
        backgroundJobClient.Schedule<CallRingTimeoutJob>(
            job => job.RunAsync(companyId, callId, CancellationToken.None),
            delay);
    }
}