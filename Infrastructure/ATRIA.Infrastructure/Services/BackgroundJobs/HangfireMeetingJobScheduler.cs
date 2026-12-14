using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Meetings.Jobs;
using Hangfire;

namespace ATRIA.Infrastructure.Services.BackgroundJobs;

// IMeetingJobScheduler'ın Hangfire ile uygulanışı.
// Schedule: işi "şu kadar sonra çalıştır" diye PostgreSQL'deki hangfire şemasına yazar ve hemen döner.
// Süre dolunca Hangfire işçisi yeni bir DI kapsamı açar, MeetingOwnerReturnJob'u oluşturur ve RunAsync'i çağırır.
// Panel (sadece geliştirmede): /hangfire > Jobs > Scheduled.
public class HangfireMeetingJobScheduler(IBackgroundJobClient backgroundJobClient) : IMeetingJobScheduler
{
    public void ScheduleOwnerReturnCheck(Guid companyId, Guid meetingId, Guid ownerId, DateTime leftAt, TimeSpan delay)
    {
        backgroundJobClient.Schedule<MeetingOwnerReturnJob>(
            job => job.RunAsync(companyId, meetingId, ownerId, leftAt, CancellationToken.None),
            delay);
    }
}