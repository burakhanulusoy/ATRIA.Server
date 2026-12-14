namespace ATRIA.Domain.Constants;

// Toplantı kapasitesinin sınırları (13 Aralık 2026 kararı: LiveKit, ekranda 25 kutu + sayfalama).
// Şirket ayarındaki varsayılan kapasite ve toplantı sırasında yöneticinin yaptığı değişiklik bu aralıkta olmalı.
public static class MeetingLimits
{
    public const int MinCapacity = 2;
    public const int MaxCapacity = 50;
}