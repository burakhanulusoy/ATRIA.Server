using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Office.Helpers;

// Ekranda görünen durumu hesaplayan TEK yer. Sıra önemli: üstteki kural alttakinin önüne geçer.
public static class PresenceRules
{
    public static PresenceStatus GetEffectiveStatus(bool isOnline, bool isAway, PresenceStatus chosenStatus)
    {
        // 1) Uygulama açık değil
        if (!isOnline)
        {
            return PresenceStatus.Offline;
        }

        // 2) İleride: İzinli (bugün onaylı izin) ve Toplantıda (odada) buraya, Uzakta'nın ÜSTÜNE gelecek.
        //    Toplantıda ekrana dokunmayan biri "Uzakta" değil "Toplantıda" görünmeli.

        // 3) 10 dakikadır hareket yok
        if (isAway)
        {
            return PresenceStatus.Away;
        }

        // 4) Kişinin seçtiği durum
        return chosenStatus;
    }
}