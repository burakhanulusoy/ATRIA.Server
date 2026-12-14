namespace ATRIA.Domain.Enums;

// Toplantı görevinin TOPLANTI SÜRERKEN durumu (kişisel görevde boş).
// Toplantı bitince kabul edilenler kişinin Görevlerim'ine düşer (WorkTask.ReleasedAt dolar) ve artık değişmez;
// oradan sonrası WorkTaskStatus (Yapılacak, Onay bekliyor, Yapıldı) ile yürür.
public enum MeetingTaskState
{

    Pending = 1,     // Verildi, kişinin "Onaylıyorum / Reddet" cevabı bekleniyor
    Accepted = 2,    // Kişi onayladı (kendine verilen görev doğrudan buradan başlar)
    Rejected = 3,    // Kişi gerekçeyle reddetti: yönetici tekrar sorar, başkasına verir ya da kaldırır
    Withdrawn = 4,   // Yönetici kaldırdı (ya da kişinin iptal isteğini kabul etti). Silinmez, tutanakta kalır.
    Cancelled = 5    // Toplantı otomatik kapandı, yanıt alınamadı (bekleyen ve reddedilen görevler)



}
















