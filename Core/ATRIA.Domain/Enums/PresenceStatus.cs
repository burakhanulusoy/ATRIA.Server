namespace ATRIA.Domain.Enums;

// Ofiste görünen durum. Bir kısmını kişi kendisi seçer, bir kısmı otomatik hesaplanır.
public enum PresenceStatus
{
    Available = 1,   // Müsait      (kişi seçer)
    Busy = 2,        // Meşgul      (kişi seçer) — mesajlar bildirim sesi çalmadan iletilir
    InMeeting = 3,   // Toplantıda  (otomatik: toplantı odasında)
    Away = 4,        // Uzakta      (otomatik: 10 dakika hareketsiz)
    OnLeave = 5,     // İzinli      (otomatik: bugün onaylı izni var)
    InField = 6,     // Sahada      (kişi seçer)
    Offline = 7,     // Çevrimdışı  (otomatik: uygulama açık değil)
    InCall = 8       // Görüşmede   (otomatik: birebir görüntülü görüşme sürüyor; kiminle olduğu görünmez)
}