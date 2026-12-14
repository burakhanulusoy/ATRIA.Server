namespace ATRIA.Domain.Enums;

// Toplantının yöneticisi neden değişti (ekrandaki bildirim metni buna göre)
public enum MeetingOwnerChangeReason
{
    Transferred = 1,         // Yönetici "Yönetici yap" ile devretti
    OwnerLeft = 2,           // Yönetici "Sadece ayrıl" dedi: hemen sıradakine geçti
    OwnerDisconnected = 3    // Yöneticinin bağlantısı koptu, 60 saniye içinde dönmedi
}