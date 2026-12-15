namespace ATRIA.Domain.Enums;

// "Bugünün akışı" dilimlerinin türü. Toplantıda ve Görüşmede aktif sayılır (içindeki uzakta süre de).
public enum ActivityTimelineState
{
    Active = 1,
    Away = 2,
    InMeeting = 3,
    InCall = 4,
    Offline = 5
}