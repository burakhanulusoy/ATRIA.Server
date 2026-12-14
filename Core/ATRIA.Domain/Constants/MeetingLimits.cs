namespace ATRIA.Domain.Constants;

// // Toplantının sayısal kuralları. Kapasite: 13 Aralık 2026 kararı (LiveKit, ekranda 25 kutu + sayfalama).
// Şirket ayarındaki varsayılan kapasite ve toplantı sırasında yöneticinin yaptığı değişiklik bu aralıkta olmalı.
public static class MeetingLimits
{
    public const int MinCapacity = 2;
    public const int MaxCapacity = 50;

    // Yöneticinin bağlantısı koparsa geri dönmesi için beklenen süre; dönmezse yöneticilik sıradakine geçer
    public const int OwnerReturnGraceSeconds = 60;
}