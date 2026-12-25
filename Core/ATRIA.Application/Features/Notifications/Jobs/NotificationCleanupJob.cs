using ATRIA.Application.Contracts.Persistence;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.Notifications.Jobs;

// Hangfire gece işi, her gece 02:15 (Türkiye): 90 günü geçen bildirimleri GERÇEKTEN siler (KVKK).
// Kaydı: Infrastructure/Extensions/RecurringJobRegistration.cs.
public class NotificationCleanupJob(INotificationStore store, ILogger<NotificationCleanupJob> logger)
{
    private const int RetentionDays = 90;

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        int deleted = await store.DeleteOlderThanAsync(DateTime.UtcNow.AddDays(-RetentionDays), cancellationToken);
        if (deleted > 0)
        {
            logger.LogInformation("Saklama temizliği: {Count} bildirim silindi", deleted);
        }
    }
}