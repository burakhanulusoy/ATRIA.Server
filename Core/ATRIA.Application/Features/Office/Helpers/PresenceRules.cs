using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Office.Helpers;

// Ekranda görünen durumu hesaplayan TEK yer. Sıra önemli: üstteki kural alttakinin önüne geçer.
public static class PresenceRules
{
    public static PresenceStatus GetEffectiveStatus(bool isOnLeave, bool isOnline, bool isInMeeting, bool isAway, PresenceStatus chosenStatus)
    {
        // 1) Bugün onaylı tam gün izni var: çevrimiçi ya da çevrimdışı, İzinli görünür (ekip "izinde" bilgisini görsün).
        //    İzin türü (hastalık dahil) ekranda görünmez: KVKK.
        if (isOnLeave)
        {
            return PresenceStatus.OnLeave;
        }

        // 2) Uygulama açık değil
        if (!isOnline)
        {
            return PresenceStatus.Offline;
        }

        // 3) Süren bir toplantının odasına bağlı. Uzakta'nın ÜSTÜNDE: toplantıda ekrana dokunmayan biri
        //    "Uzakta" değil "Toplantıda" görünmeli. Gizli toplantıda da sadece "Toplantıda" (hangi toplantı olduğu görünmez).
        if (isInMeeting)
        {
            return PresenceStatus.InMeeting;
        }

        // 4) 10 dakikadır hareket yok
        if (isAway)
        {
            return PresenceStatus.Away;
        }

        // 5) Kişinin seçtiği durum
        return chosenStatus;
    }
}