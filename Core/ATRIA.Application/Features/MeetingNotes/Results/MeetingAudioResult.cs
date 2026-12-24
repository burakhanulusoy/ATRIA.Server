namespace ATRIA.Application.Features.MeetingNotes.Results;

// Gönderilen parçanın sonucu. Konuşmanın yazısı DÖNMEZ: onu kimse göremez.
public record MeetingAudioResult(
    MeetingAudioOutcome Outcome,
    bool IsSoundPoor);              // true: "Sesin bozuk geliyor" uyarısını göster (sadece bu kişide)

// Tarayıcı elindeki sesi ne yapsın?
public enum MeetingAudioOutcome
{
    Saved = 1,      // Yazıldı: sesi sil
    TryAgain = 2,   // Yapay zekâ şu an cevap vermiyor: sesi en fazla 10 dakika sakla, yeniden gönder
    Discarded = 3   // Not alma kapalı ya da kişi kabul etmemiş: sesi sil, durumu yeniden iste
}