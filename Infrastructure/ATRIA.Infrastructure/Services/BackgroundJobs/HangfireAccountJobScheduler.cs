using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.People.Jobs;
using Hangfire;

namespace ATRIA.Infrastructure.Services.BackgroundJobs;

// IAccountJobScheduler'ın Hangfire ile uygulanışı (HangfireCallJobScheduler ile aynı yapı).
public class HangfireAccountJobScheduler(IBackgroundJobClient backgroundJobClient) : IAccountJobScheduler
{
    public void SchedulePendingPhoneChange(Guid userId, TimeSpan delay)
    {
        backgroundJobClient.Schedule<PendingPhoneChangeJob>(job => job.RunAsync(userId, CancellationToken.None), delay);
    }
}