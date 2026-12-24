using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Constants;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.MeetingNotes.Jobs;

// Hangfire gece işi, her gece 02:30 (Türkiye). Kaydı: Infrastructure/Extensions/RecurringJobRegistration.cs.
//   1) Kabul ve vazgeçme kayıtları 2 yıl sonra GERÇEKTEN silinir (KVKK).
//   2) "İstemiyorum" cevapları toplantı bitince silinir; o an silinemediyse burada gider.
public class MeetingNotesCleanupJob(IMeetingNoteStore store, ILogger<MeetingNotesCleanupJob> logger)
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        DateTime now = DateTime.UtcNow;

        int consents = await store.DeleteConsentsBeforeAsync(now.AddYears(-MeetingNotesLimits.ConsentRetentionYears), cancellationToken);
        int declined = await store.DeleteDeclinedBeforeAsync(now.AddDays(-1), cancellationToken);

        if (consents + declined > 0)
        {
            logger.LogInformation("Saklama temizliği: {Count} not alma cevabı silindi", consents + declined);
        }
    }
}