namespace ATRIA.Application.Contracts.Infrastructure;

// Hangfire'ın kendi kayıtlarından okur: kuyruk ve tekrarlayan işler (Sistem durumu ekranı).
public interface IBackgroundJobMonitor
{
    Task<BackgroundJobsSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default);
}

public record BackgroundJobsSnapshot(
    long EnqueuedCount,             // Sırada bekleyen
    long FailedLast24Hours,         // Bütün denemeleri bitip başarısız olan (e-posta kuyruğu dahil)
    IReadOnlyList<RecurringJobSnapshot> RecurringJobs);

public record RecurringJobSnapshot(string Id, DateTime? LastRunAt, BackgroundJobOutcome Outcome, DateTime? NextRunAt);

public enum BackgroundJobOutcome
{
    NeverRan = 1,
    Succeeded = 2,
    Running = 3,     // Çalışıyor ya da kuyrukta
    Retrying = 4,    // Hata aldı, Hangfire tekrar deneyecek
    Failed = 5       // Bütün denemeler bitti
}