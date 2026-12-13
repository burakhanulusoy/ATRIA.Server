using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Office.Helpers;

// Ekranda görünen durumu hesaplayan TEK yer. Sıra önemli: üstteki kural alttakinin önüne geçer.
public static class PresenceRules
{
    public static PresenceStatus GetEffectiveStatus(bool isOnLeave, bool isOnline, bool isAway, PresenceStatus chosenStatus)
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

        // 3) İleride: Toplantıda (odada) buraya, Uzakta'nın ÜSTÜNE gelecek.
        //    Toplantıda ekrana dokunmayan biri "Uzakta" değil "Toplantıda" görünmeli.

        // 4) 10 dakikadır hareket yok
        if (isAway)
        {
            return PresenceStatus.Away;
        }

        // 5) Kişinin seçtiği durum
        return chosenStatus;
    }
}