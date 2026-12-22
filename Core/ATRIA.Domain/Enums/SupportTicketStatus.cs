namespace ATRIA.Domain.Enums;

// Durumu kimse elle seçmez, yazışma belirler (SupportTicketFlow).
public enum SupportTicketStatus
{
    WaitingForAtria = 1,      // Yeni açıldı ya da müşteri yazdı
    WaitingForCustomer = 2,   // Atria cevapladı
    Resolved = 3,             // Taraflardan biri "çözüldü" dedi; 7 gün içinde yazılırsa yeniden açılır
    Closed = 4                // 7 gün geçti, artık yazılamaz
}