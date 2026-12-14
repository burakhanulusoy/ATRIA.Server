namespace ATRIA.Domain.Enums;

// Kişinin toplantıyla ilişkisi. Bağlı olup olmadığı ayrı alanda (IsConnected): Wi-Fi kopan kişi hâlâ Admitted'dır,
// geri dönünce bekleme odasına girmeden aynı odaya bağlanır.
public enum MeetingParticipantStatus
{
    Invited = 1,      // Davet edildi, henüz katılmadı
    Requested = 2,    // Davetsiz; katılma isteği gönderdi, bekleme odasında
    Admitted = 3,     // İçeri alındı (açan kişi, kabul edilen istek ya da daveti kabul eden)
    Rejected = 4,     // İsteği reddedildi ya da daveti reddetti
    Removed = 5       // Yönetici toplantıdan çıkardı; istek gönderemez, ancak yönetici yeniden davet ederse döner
}