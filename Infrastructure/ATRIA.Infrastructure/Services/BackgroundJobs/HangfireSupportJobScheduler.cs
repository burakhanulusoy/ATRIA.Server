using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Support.Jobs;
using Hangfire;

namespace ATRIA.Infrastructure.Services.BackgroundJobs;

// ISupportJobScheduler'ın Hangfire ile uygulanışı
public class HangfireSupportJobScheduler(IBackgroundJobClient backgroundJobClient) : ISupportJobScheduler
{
    public void EnqueueAnswerEmail(Guid messageId)
    {
        backgroundJobClient.Enqueue<SupportAnswerEmailJob>(job => job.RunAsync(messageId, CancellationToken.None));
    }
}