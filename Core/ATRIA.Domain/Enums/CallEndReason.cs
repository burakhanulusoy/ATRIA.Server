namespace ATRIA.Domain.Enums;

// Arama neden bitti? Sadece canlı bildirimde (CallEnded) gider, tabloda tutulmaz; kalıcı olan sonuç (CallOutcome).
public enum CallEndReason
{
    HungUp = 1,       // Görüşme sürerken taraflardan biri kapattı            -> Completed
    Declined = 2,     // Aranan reddetti                                         -> Declined
    Cancelled = 3,    // Arayan çalarken vazgeçti (ya da 30 saniye doldu)        -> Missed
    NoAnswer = 4      // Sunucunun yedek kontrolü: hâlâ çalıyordu                -> Missed
}