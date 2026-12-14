namespace ATRIA.Domain.Enums;

// Toplantı görevinin geçmişindeki olaylar (tutanakta "kim, ne zaman, gerekçe")
public enum WorkTaskAction
{
    Assigned = 1,          // Yönetici görevi verdi
    Accepted = 2,          // Kişi onayladı
    Rejected = 3,          // Kişi reddetti (not: gerekçe)
    Edited = 4,            // Yönetici başlığı, notu ya da tarihi değiştirdi: tekrar onaya düştü
    Reassigned = 5,        // Yönetici başkasına verdi: yeni kişinin onayı bekleniyor
    Withdrawn = 6,         // Yönetici kaldırdı
    CancelRequested = 7,   // Kişi kabul ettiği görevin iptalini istedi (not: gerekçe)
    CancelApproved = 8,    // Yönetici iptal isteğini kabul etti: görev kişinin isteğiyle kaldırıldı
    CancelDeclined = 9,    // Yönetici iptal isteğini reddetti ya da toplantı istek yanıtlanmadan bitti: görev kişide kalır
    AutoCancelled = 10,    // Toplantı otomatik kapandı, yanıt alınamadı: görev iptal oldu

    // ---------- Toplantıdan sonra (Görevlerim) ----------
    Completed = 11,         // Kişi "Yaptım" dedi: onay bekliyor (ya da onay gerekmiyorsa doğrudan yapıldı)
    CompletionUndone = 12,  // Kişi onay beklerken "Yaptım"ı geri aldı
    Approved = 13,          // Onaylayıcı onayladı: Yapıldı
    Returned = 14           // Onaylayıcı onaylamadı (not zorunlu): görev tekrar Yapılacak
}