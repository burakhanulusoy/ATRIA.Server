namespace ATRIA.Domain.Enums;

// Birebir görüntülü aramanın canlı hâli
public enum CallStatus
{
    Ringing = 1,   // Çalıyor: aranan henüz açmadı
    Active = 2,    // Sürüyor: aranan açtı
    Ended = 3      // Bitti (sonucu Outcome'da)
}