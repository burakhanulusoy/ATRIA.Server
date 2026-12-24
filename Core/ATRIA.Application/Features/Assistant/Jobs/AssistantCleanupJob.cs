using ATRIA.Application.Contracts.Persistence;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.Assistant.Jobs;

// Hangfire gece işi, her gece 02:00 (Türkiye): 90 günü geçen Asistan mesajlarını GERÇEKTEN siler (KVKK).
// Kaydı: Infrastructure/Extensions/RecurringJobRegistration.cs.
public class AssistantCleanupJob(IAssistantMessageStore store, ILogger<AssistantCleanupJob> logger)
{
    private const int RetentionDays = 90;

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        int deleted = await store.DeleteOlderThanAsync(DateTime.UtcNow.AddDays(-RetentionDays), cancellationToken);
        if (deleted > 0)
        {
            logger.LogInformation("Saklama temizliği: {Count} Asistan mesajı silindi", deleted);
        }
    }
}