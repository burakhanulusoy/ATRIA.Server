using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Constants;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.MeetingNotes.Jobs;

// Not almanın Hangfire temizlik işleri. Kaydı: Infrastructure/Extensions/RecurringJobRegistration.cs.
public class MeetingNotesCleanupJob(
    IMeetingNoteStore store, IMeetingNotePartStore partStore, ILogger<MeetingNotesCleanupJob> logger)
{
    // Her gece 02:30 (Türkiye):
    //   1) Kabul ve vazgeçme kayıtları 2 yıl sonra GERÇEKTEN silinir (KVKK).
    //   2) "İstemiyorum" cevapları toplantı bitince silinir; o an silinemediyse burada gider.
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

    // Saatte bir: özeti çıkmamış konuşmalar. Saatlik çalıştığı için 23 saati geçenler silinir, hiçbiri 24 saati aşmaz.
    public async Task DeleteSpeechAsync(CancellationToken cancellationToken)
    {
        DateTime createdBefore = DateTime.UtcNow - MeetingNotesLimits.SpeechRetention;

        int parts = await partStore.DeleteBeforeAsync(createdBefore, cancellationToken);
        await store.FailUnfinishedSummariesBeforeAsync(createdBefore, cancellationToken);

        if (parts > 0)
        {
            logger.LogInformation("Saklama temizliği: {Count} konuşma parçası silindi", parts);
        }
    }
}