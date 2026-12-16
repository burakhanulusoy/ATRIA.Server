namespace ATRIA.Domain.Enums;

// "Bugünün akışı" dilimlerinin türü. Toplantıda ve Görüşmede aktif sayılır (içindeki uzakta süre de).
// Öğle arası hiçbir süreye sayılmaz (şirket ayarı; mesaiden düşülür).
public enum ActivityTimelineState
{
    Active = 1,
    Away = 2,
    InMeeting = 3,
    InCall = 4,
    Offline = 5,
    LunchBreak = 6
}