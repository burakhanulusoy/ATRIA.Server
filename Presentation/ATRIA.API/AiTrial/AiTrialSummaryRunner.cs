namespace ATRIA.API.AiTrial;

// "Bitir ve özetle"den sonra arka planda çalışır: yoldaki son sesleri bekler, sonra özeti çıkarır.
public class AiTrialSummaryRunner(AiTrialSummarizer summarizer, ILogger<AiTrialSummaryRunner> logger)
{
    // Herkesin sayfası bitişi 3 saniyede bir sorarak öğrenir ve elindeki son cümleyi gönderir
    private static readonly TimeSpan LastWordsWindow = TimeSpan.FromSeconds(12);
    private static readonly TimeSpan MaxPendingWait = TimeSpan.FromSeconds(90);

    public async Task RunAsync(AiTrialRoom room)
    {
        try
        {
            await Task.Delay(LastWordsWindow);
            room.StopAudio();

            DateTime waitUntil = DateTime.UtcNow + MaxPendingWait;
            while (room.PendingAudioCount > 0 && DateTime.UtcNow < waitUntil)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(500));
            }

            room.SetSummary(await summarizer.SummarizeAsync(room));
        }
        catch (AiTrialException exception)
        {
            room.SetFailed(exception.Message);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Deneme toplantısının özeti çıkarılamadı.");
            room.SetFailed("Özet çıkarılamadı. Ayrıntı Seq'te.");
        }
    }
}