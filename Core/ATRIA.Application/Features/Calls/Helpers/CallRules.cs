using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Calls.Helpers;

// Birebir aramanın kuralları TEK yerde (14 Aralık 2026 kararları)
public static class CallRules
{
    // 30 saniye cevap yoksa cevapsız: sayacı Angular (arayan tarafta) tutar ve "vazgeç" der.
    public static readonly TimeSpan RingTimeout = TimeSpan.FromSeconds(30);

    // Sekme kapandıysa ya da sayaç çalışmadıysa: sunucu 45. saniyede hâlâ çalıyorsa cevapsız yazar (Hangfire)
    public static readonly TimeSpan ServerRingTimeout = TimeSpan.FromSeconds(45);

    public const int MaxParticipants = 2;


    // Neden bittiyse sonucu: sohbetteki not buna göre yazılır.
    // wasAnswered: arama açılmış mıydı? Açılmış görüşme nasıl biterse bitsin (kapattı, koptu, toplantıya geçti) "Tamamlandı";
    // çalarken biten arama reddedilmediyse "Cevapsız".
    public static CallOutcome OutcomeFor(CallEndReason reason, bool wasAnswered)
    {
        if (reason == CallEndReason.Declined)
        {
            return CallOutcome.Declined;
        }

        return wasAnswered ? CallOutcome.Completed : CallOutcome.Missed;
    }

    // Nottaki süre: dakika, en az 1 ("Görüntülü görüşme · 1 dk")
    public static int DurationMinutes(int durationSeconds)
    {
        return Math.Max(1, (int)Math.Round(durationSeconds / 60.0));
    }
}