using ATRIA.Application.Contracts.Infrastructure;
using Hangfire;
using Hangfire.States;
using Hangfire.Storage;

namespace ATRIA.Infrastructure.Services.SystemHealth;

// Hangfire'ın kendi tablolarından kuyruk ve tekrarlayan işler. Hangfire'ın okuma arayüzü eşzamanlı (async değil),
// bu yüzden ayrı bir iş parçacığında çalışır.
public class HangfireJobMonitor(JobStorage jobStorage) : IBackgroundJobMonitor
{
    public async Task<BackgroundJobsSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default)
    {
        return await Task.Run(ReadSnapshot, cancellationToken);
    }

    private BackgroundJobsSnapshot ReadSnapshot()
    {
        IMonitoringApi monitoring = jobStorage.GetMonitoringApi();
        long enqueuedCount = monitoring.GetStatistics().Enqueued;
        long failedLast24Hours = monitoring.HourlyFailedJobs().Values.Sum();

        using IStorageConnection connection = jobStorage.GetConnection();
        List<RecurringJobSnapshot> jobs = connection.GetRecurringJobs()
            .Where(j => !j.Removed)
            .Select(j => new RecurringJobSnapshot(j.Id, AsUtc(j.LastExecution), ToOutcome(j), AsUtc(j.NextExecution)))
            .ToList();

        return new BackgroundJobsSnapshot(enqueuedCount, failedLast24Hours, jobs);
    }

    private static BackgroundJobOutcome ToOutcome(RecurringJobDto job)
    {
        if (job.LastExecution is null)
        {
            return BackgroundJobOutcome.NeverRan;
        }

        // Başarılı işin kaydı 1 saat sonra silinir (SucceededJobExpirationFilter) ve durumu boş gelir.
        // Başarısız işin kaydı silinmez; yani "çalışmış ama durumu yok" başarılı demektir.
        if (job.LastJobState is null || job.LastJobState == SucceededState.StateName)
        {
            return BackgroundJobOutcome.Succeeded;
        }

        if (job.LastJobState == FailedState.StateName)
        {
            return BackgroundJobOutcome.Failed;
        }

        // Scheduled: hata aldı, bir süre sonra tekrar denenecek. Kalanlar: kuyrukta ya da çalışıyor.
        return job.LastJobState == ScheduledState.StateName
            ? BackgroundJobOutcome.Retrying
            : BackgroundJobOutcome.Running;
    }

    private static DateTime? AsUtc(DateTime? value)
    {
        return value is DateTime time ? DateTime.SpecifyKind(time, DateTimeKind.Utc) : null;
    }
}