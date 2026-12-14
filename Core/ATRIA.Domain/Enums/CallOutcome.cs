namespace ATRIA.Domain.Enums;

// Aramanın sonucu: sohbetteki not buna göre yazılır (14 Aralık 2026 kararı)
public enum CallOutcome
{
    Completed = 1,   // Açıldı ve kapandı: "Görüntülü görüşme · 12 dk"
    Declined = 2,    // Aranan reddetti: arayana "Ahmet aramayı reddetti", aranana "Aramayı reddettiniz"
    Missed = 3       // Cevap gelmedi ya da arayan çalarken vazgeçti: "Cevapsız görüntülü arama"
}