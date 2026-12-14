namespace ATRIA.Domain.Enums;

// Arama neden bitti? Sadece canlı bildirimde (CallEnded) gider, tabloda tutulmaz; kalıcı olan sonuç (CallOutcome).
// Açılmış görüşmede "kapattı / koptu / toplantıya geçti" -> Completed; çalarken -> Missed (CallRules.OutcomeFor).
public enum CallEndReason
{
    HungUp = 1,       // Görüşme sürerken taraflardan biri kapattı            -> Completed
    Declined = 2,     // Aranan reddetti                                         -> Declined
    Cancelled = 3,    // Arayan çalarken vazgeçti (ya da 30 saniye doldu)        -> Missed
    NoAnswer = 4,     // Sunucunun yedek kontrolü: hâlâ çalıyordu                -> Missed
    Disconnected = 5, // Taraflardan biri odadan gerçekten ayrıldı (LiveKit "ayrıldı" olayı; sekme kapandı, bağlantı döndürülemedi)
    JoinedMeeting = 6 // Taraflardan biri bir toplantıya katıldı (toplantı görüşmeden önemli, 14 Aralık 2026 kararı)
}